using New_Scripts.Dev.Clip;
using NUnit.Framework;

namespace RockTheGame.Tests
{
    public class ObsAuthTests
    {
        [Test]
        public void Compute_MatchesObsV5Algorithm() =>
            Assert.AreEqual("1Ct943GAT+6YQUUX47Ia/ncufilbe6+oD6lY+5kaCu4=",
                ObsAuth.Compute("supersecretpassword",
                    "lM1GncleQOaCu9lT1yeUZhFYnqhsLLP1G5lAGo3ixaI=",
                    "+IxH4CnCiqpX1rM9scsNynZzbOe4KhDeYcTNS3PDaeY="));
    }
}
