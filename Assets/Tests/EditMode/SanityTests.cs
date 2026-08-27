using NUnit.Framework;

namespace SonDirenis.Tests.EditMode
{
    /// <summary>
    /// Iskelet dogrulama testi: asmdef zinciri ve Unity Test Framework wiring'i
    /// dogru kuruldu mu, batchmode calistirmasi bunu yakalar.
    /// </summary>
    public class SanityTests
    {
        [Test]
        public void Iskelet_Kuruldu()
        {
            Assert.Pass("Asmdef ve test altyapisi calisiyor.");
        }
    }
}
