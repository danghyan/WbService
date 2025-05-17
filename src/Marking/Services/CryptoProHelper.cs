using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography.Pkcs;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Threading.Tasks;

namespace Marking.Services
{
    public static class CryptoProHelper
    {
        public static byte[] SignDetached(string data, string certSubjectName)
        {
            var certStore = new X509Store(StoreName.My, StoreLocation.CurrentUser);
            certStore.Open(OpenFlags.ReadOnly);

            var certs = certStore.Certificates.Find(X509FindType.FindBySubjectName, certSubjectName, false);
            if (certs.Count == 0)
                throw new Exception("Сертификат не найден");

            var cert = certs[0];
            var contentInfo = new ContentInfo(Encoding.UTF8.GetBytes(data));
            var signedCms = new SignedCms(contentInfo, detached: true);
            var cmsSigner = new CmsSigner(cert)
            {
                IncludeOption = X509IncludeOption.EndCertOnly
            };

            signedCms.ComputeSignature(cmsSigner);
            return signedCms.Encode();
        }

        public static string GetCertificateBase64(string subjectName)
        {
            var store = new X509Store(StoreName.My, StoreLocation.CurrentUser);
            store.Open(OpenFlags.ReadOnly);

            var certs = store.Certificates.Find(X509FindType.FindBySubjectName, subjectName, false);
            if (certs.Count == 0)
                throw new Exception("Сертификат не найден");

            return Convert.ToBase64String(certs[0].RawData);
        }
    }
}
