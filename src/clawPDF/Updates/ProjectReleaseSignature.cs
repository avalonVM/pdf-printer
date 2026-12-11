using System;
using System.IO;
using System.Security.Cryptography;

namespace clawSoft.clawPDF.Updates
{
    internal static class ProjectReleaseSignature
    {
        private const string PublicKey = "<RSAKeyValue><Modulus>xTG1Z7veKwx2EIsdB4AiOV4zP1eDljPcQURswFxWROQrTPSno8xw5vQpg7InggMgqEXOqunOT9ymNCyeUOA5wC8Y+6VoHzobePg37WjzKVNF6/ehdm2NCQFTCMi33NM2vEvH1hnZuSJejPmnO6EFptzbztLXmdtBJVfapnMANhO5WlLWwjhahR/Hx6koWiubYSbekdeYajH7TtI0YXT7AKpUxrWuKePy+hP6wZ3AigBdysElChnwY3qGUBP6R7SfZLA062pZfvbqr3v9vAZ+VG9XU+j+2MTorCrmLV21XXFMj4DuSqKG2DsZ2+wFZVfws/heUBpFaPMDMbt1IGn3W6/GAAhkPdbVtZ3lApzoN5sDHt441pqG9By0e/iXv8FO7OfJNYESD/R2uI4zyIsd7s+i8ok7Qdhm5MWfoOsj9+B+V1jOuJysur4gwAmQ8YIyidngaJOLxnTV9hShlyktGdNWMv9sgEImREcgeLvjloXHXAb+an0sfM1HaEGkPo6F</Modulus><Exponent>AQAB</Exponent></RSAKeyValue>";
        internal const int SignatureBytes = 384;

        internal static bool Verify(Stream package, byte[] signature)
        {
            if (signature == null || signature.Length != SignatureBytes)
                return false;
            using (var rsa = new RSACng())
            {
                rsa.FromXmlString(PublicKey);
                return rsa.VerifyData(package, signature, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
            }
        }
    }
}
