using System.Net.Http.Headers;
using System.Security.Cryptography.X509Certificates;
using System.Text.Json;
using System.Text;
using Marking.Interfaces;
using Marking.Models;
using System.Security.Cryptography.Pkcs;

namespace Marking.Services
{
    public class MarkingService : IMarkingService
    {
        private readonly HttpClient _httpClient;
        private readonly ICrptAuthService _authService;
        private readonly CrptCredentials _creds;

        public MarkingService(HttpClient httpClient, ICrptAuthService authService, CrptCredentials creds)
        {
            _httpClient = httpClient;
            _authService = authService;
            _creds = creds;
        }

        public async Task<string> SubmitProductRequestAsync(object productPayload)
        {
            var token = await _authService.GetAccessTokenAsync();

            var jsonPayload = JsonSerializer.Serialize(productPayload);
            var signed = SignJsonDetached(Encoding.UTF8.GetBytes(jsonPayload));

            var body = new
            {
                product_document = productPayload,
                signature = Convert.ToBase64String(signed)
            };

            var request = new HttpRequestMessage(HttpMethod.Post, "/api/v3/lk/documents/create")
            {
                Content = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json")
            };
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

            var response = await _httpClient.SendAsync(request);
            response.EnsureSuccessStatusCode();

            return await response.Content.ReadAsStringAsync();
        }

        private byte[] SignJsonDetached(byte[] data)
        {
            var cert = new X509Certificate2(_creds.CertPath, _creds.CertPassword, X509KeyStorageFlags.Exportable);

            var contentInfo = new ContentInfo(data);
            var cms = new SignedCms(contentInfo, detached: true);
            var signer = new CmsSigner(SubjectIdentifierType.IssuerAndSerialNumber, cert);

            cms.ComputeSignature(signer);
            return cms.Encode();
        }
    }
}
