
using System.Net;
using System.Net.Security;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace laba1_Lavreniuk_FIT2_4.Services;

public class CertificatePinningService
{
    private const string ServerUrl = "https://example.com/";

    private const string PinnedCertificateHash =
        "56986996436E5EFD8E9355479C92C97AC3A5C1D25699783239674CB44D0C5220";

    public async Task<bool> TestConnectionAsync()
    {
        using var handler = new HttpClientHandler();

        handler.ServerCertificateCustomValidationCallback =
            (request, certificate, chain, errors) =>
            {
                // Сертифікат має пройти стандартну перевірку Windows/Android.
                if (errors != SslPolicyErrors.None || certificate == null)
                    return false;

                // Додаткова перевірка SHA-256 відбитка.
                string actualHash =
                    certificate.GetCertHashString(HashAlgorithmName.SHA256);

                return string.Equals(
                    actualHash,
                    PinnedCertificateHash,
                    StringComparison.OrdinalIgnoreCase);
            };

        using var client = new HttpClient(handler)
        {
            Timeout = TimeSpan.FromSeconds(15)
        };

        try
        {
            using var response = await client.GetAsync(ServerUrl);

            return response.IsSuccessStatusCode;
        }
        catch
        {
            return false;
        }
    }
}
