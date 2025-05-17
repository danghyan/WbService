
// CryptoProSigner.cs
using System;
using System.Text;

public class CryptoProSigner
{
    private readonly string subjectName;

    public CryptoProSigner(string subjectName)
    {
        this.subjectName = subjectName;
    }

    public string CreateSignature(string data, bool detached)
    {
        Type storeType = Type.GetTypeFromProgID("CAdESCOM.Store");
        dynamic store = Activator.CreateInstance(storeType);
        store.Open(2, "My", 0);

        dynamic cert = null;
        foreach (dynamic c in store.Certificates)
        {
            if (c.SubjectName.Contains(subjectName) && c.HasPrivateKey)
            {
                cert = c;
                break;
            }
        }

        if (cert == null)
            throw new Exception($"Сертификат с именем '{subjectName}' не найден в хранилище");

        dynamic signer = Activator.CreateInstance(Type.GetTypeFromProgID("CAdESCOM.CPSigner"));
        signer.Certificate = cert;

        dynamic signedData = Activator.CreateInstance(Type.GetTypeFromProgID("CAdESCOM.CadesSignedData"));
        signedData.ContentEncoding = 1;
        signedData.Content = Convert.ToBase64String(Encoding.UTF8.GetBytes(data.Trim()));

        string signature = signedData.SignCades(signer, 1, detached);
        return signature.Replace("\r", "").Replace("\n", "");
    }
}
