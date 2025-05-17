using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Marking.Services
{
    public static class CryptoProGostHelper
    {
        public static string SignDetachedGost(string data, string subjectName)
        {
            var progIdSigner = Type.GetTypeFromProgID("CAdESCOM.CPSigner");
            var progIdSignedData = Type.GetTypeFromProgID("CAdESCOM.SignedData");
            if (progIdSigner == null || progIdSignedData == null)
                throw new Exception("CAdESCOM не установлен. Убедись, что установлен КриптоПро CSP и CAdESCOM (например, плагин для браузера)");

            dynamic signer = Activator.CreateInstance(progIdSigner);
            signer.Certificate = GetCertificateByInn(subjectName);
            signer.Options = 1;

            dynamic signedData = Activator.CreateInstance(progIdSignedData);
            signedData.Content = data;

            string signature = signedData.SignCades(signer, 1, true);
            return signature;
        }

        private static dynamic GetCertificateByInn(string inn)
        {
            var progIdStore = Type.GetTypeFromProgID("CAdESCOM.Store");
            if (progIdStore == null)
                throw new Exception("CAdESCOM.Store не доступен. Убедись, что установлен КриптоПро");

            dynamic store = Activator.CreateInstance(progIdStore);
            store.Open(2, "My", 0);
            var certs = store.Certificates;

            for (int i = 1; i <= certs.Count; i++)
            {
                dynamic cert = certs.Item(i);
                if (cert.SubjectName.Contains("INN=" + inn))
                    return cert;
            }
            throw new Exception("Не найден сертификат с ИНН: " + inn);
        }
    }
}
