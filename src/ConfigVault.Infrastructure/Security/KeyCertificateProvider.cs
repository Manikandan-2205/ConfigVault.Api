using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using ConfigVault.Application.Common.Options;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ConfigVault.Infrastructure.Security;

/// <summary>
/// Provides two separate RSA X.509 certificates:
/// 1) Key Wrapping Certificate (protects per-application AES-256 data keys and MFA secrets)
/// 2) JWT Signing Certificate (signs and validates RS256 access tokens)
/// Production MUST configure thumbprints in the Windows Certificate Store.
/// Development automatically creates DPAPI-protected local certificates outside the repo and database.
/// </summary>
public sealed class KeyCertificateProvider : IDisposable
{
    private readonly SecurityOptions _options;
    private readonly ILogger<KeyCertificateProvider> _logger;
    private readonly bool _isDevelopment;
    private readonly Dictionary<string, X509Certificate2> _wrappingCertsByThumbprint = new(StringComparer.OrdinalIgnoreCase);

    public X509Certificate2 ActiveKeyWrappingCertificate { get; }
    public X509Certificate2 JwtSigningCertificate { get; }

    public KeyCertificateProvider(
        IOptions<SecurityOptions> options,
        ILogger<KeyCertificateProvider> logger,
        bool isDevelopment)
    {
        _options = options.Value;
        _logger = logger;
        _isDevelopment = isDevelopment;

        ActiveKeyWrappingCertificate = ResolveCertificate(
            _options.KeyWrappingCertThumbprint,
            "key-wrapping",
            "CN=ConfigVault Dev Key Wrapping");

        _wrappingCertsByThumbprint[Normalize(ActiveKeyWrappingCertificate.Thumbprint)] = ActiveKeyWrappingCertificate;

        foreach (var previousThumbprint in _options.PreviousKeyWrappingCertThumbprints ?? [])
        {
            if (string.IsNullOrWhiteSpace(previousThumbprint)) continue;
            var prev = LoadFromStore(previousThumbprint);
            if (prev is not null)
            {
                _wrappingCertsByThumbprint[Normalize(prev.Thumbprint)] = prev;
            }
        }

        JwtSigningCertificate = ResolveCertificate(
            _options.JwtSigningCertThumbprint,
            "jwt-signing",
            "CN=ConfigVault Dev JWT Signing");

        if (string.Equals(
                Normalize(ActiveKeyWrappingCertificate.Thumbprint),
                Normalize(JwtSigningCertificate.Thumbprint),
                StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                "Key wrapping and JWT signing must use separate X.509 certificates.");
        }
    }

    public X509Certificate2 GetKeyWrappingCertificate(string thumbprint)
    {
        var key = Normalize(thumbprint);
        if (_wrappingCertsByThumbprint.TryGetValue(key, out var cert))
        {
            return cert;
        }

        var loaded = LoadFromStore(key);
        if (loaded is not null)
        {
            _wrappingCertsByThumbprint[key] = loaded;
            return loaded;
        }

        throw new InvalidOperationException(
            $"Key wrapping certificate with thumbprint '{thumbprint}' was not found.");
    }

    private X509Certificate2 ResolveCertificate(string? thumbprint, string devFilePrefix, string devSubject)
    {
        if (!string.IsNullOrWhiteSpace(thumbprint))
        {
            return LoadFromStore(thumbprint)
                ?? throw new InvalidOperationException(
                    $"Configured certificate '{thumbprint}' was not found in {_options.CertificateStoreLocation}\\{_options.CertificateStoreName} or lacks a private key.");
        }

        if (!_isDevelopment)
        {
            throw new InvalidOperationException(
                $"Certificate thumbprint for '{devFilePrefix}' must be configured outside Development.");
        }

        _logger.LogWarning(
            "Using auto-generated DPAPI-protected DEVELOPMENT certificate for {Purpose}. Configure Windows Certificate Store thumbprints for Production.",
            devFilePrefix);

        return LoadOrCreateDevCertificate(devFilePrefix, devSubject);
    }

    private X509Certificate2? LoadFromStore(string thumbprint)
    {
        var normalized = Normalize(thumbprint);
        var location = Enum.TryParse<StoreLocation>(_options.CertificateStoreLocation, true, out var loc)
            ? loc
            : StoreLocation.LocalMachine;

        using var store = new X509Store(_options.CertificateStoreName, location);
        store.Open(OpenFlags.ReadOnly | OpenFlags.OpenExistingOnly);
        var matches = store.Certificates.Find(X509FindType.FindByThumbprint, normalized, validOnly: false);
        var cert = matches.OfType<X509Certificate2>().FirstOrDefault(c => c.HasPrivateKey);
        return cert;
    }

    private static X509Certificate2 LoadOrCreateDevCertificate(string prefix, string subject)
    {
        var dir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "ConfigVault",
            "dev-certs");
        Directory.CreateDirectory(dir);

        var pfxPath = Path.Combine(dir, $"{prefix}.pfx.dpapi");
        if (File.Exists(pfxPath))
        {
            var protectedBytes = File.ReadAllBytes(pfxPath);
            var rawPfx = OperatingSystem.IsWindows()
                ? ProtectedData.Unprotect(protectedBytes, null, DataProtectionScope.CurrentUser)
                : protectedBytes;
            try
            {
                return X509CertificateLoader.LoadPkcs12(
                    rawPfx,
                    password: null,
                    X509KeyStorageFlags.EphemeralKeySet | X509KeyStorageFlags.Exportable);
            }
            finally
            {
                CryptographicOperations.ZeroMemory(rawPfx);
            }
        }

        using var rsa = RSA.Create(3072);
        var req = new CertificateRequest(subject, rsa, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        req.CertificateExtensions.Add(new X509BasicConstraintsExtension(false, false, 0, false));
        req.CertificateExtensions.Add(new X509KeyUsageExtension(
            X509KeyUsageFlags.KeyEncipherment | X509KeyUsageFlags.DataEncipherment | X509KeyUsageFlags.DigitalSignature,
            critical: true));

        using var generated = req.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddYears(5));
        var exported = generated.Export(X509ContentType.Pfx);
        try
        {
            var toWrite = OperatingSystem.IsWindows()
                ? ProtectedData.Protect(exported, null, DataProtectionScope.CurrentUser)
                : exported;
            File.WriteAllBytes(pfxPath, toWrite);

            return X509CertificateLoader.LoadPkcs12(
                exported,
                password: null,
                X509KeyStorageFlags.EphemeralKeySet | X509KeyStorageFlags.Exportable);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(exported);
        }
    }

    private static string Normalize(string thumbprint) =>
        thumbprint.Replace(" ", string.Empty, StringComparison.Ordinal)
                  .Replace(":", string.Empty, StringComparison.Ordinal)
                  .Trim()
                  .ToUpperInvariant();

    public void Dispose()
    {
        foreach (var cert in _wrappingCertsByThumbprint.Values.Distinct())
        {
            cert.Dispose();
        }
        JwtSigningCertificate.Dispose();
    }
}
