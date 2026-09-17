using NUnit.Framework;

namespace GetOut.Sound.Tests
{
    public class VolumeMappingTests
    {
        [Test]
        public void 최대값1은_0dB이다()
        {
            float db = VolumeMapping.ToDecibel(1f);
            Assert.AreEqual(0f, db, 0.001f);
        }

        [Test]
        public void 최소값0은_무음_마이너스80dB이다()
        {
            float db = VolumeMapping.ToDecibel(0f);
            Assert.AreEqual(-80f, db, 0.001f);
        }

        [Test]
        public void 절반0점5는_약_마이너스6dB이다()
        {
            float db = VolumeMapping.ToDecibel(0.5f);
            Assert.AreEqual(-6.02f, db, 0.01f);
        }

        [Test]
        public void 범위밖_값은_클램프된다()
        {
            float db = VolumeMapping.ToDecibel(2f);
            Assert.AreEqual(0f, db, 0.001f);
            db = VolumeMapping.ToDecibel(-1f);
            Assert.AreEqual(-80f, db, 0.001f);
        }

        [Test]
        public void dB로_바꾸고_되돌리면_원래_값이다()
        {
            float db = VolumeMapping.ToDecibel(0.3f);
            float back = VolumeMapping.ToNormalized(db);
            Assert.AreEqual(0.3f, back, 0.001f);
        }
        [Test]
        public void 범위밖_값을_되돌리면_클램프된_값이다()
        {
            Assert.AreEqual(0f, VolumeMapping.ToNormalized(-80f), 0.001f);    // 무음 하한
            Assert.AreEqual(0f, VolumeMapping.ToNormalized(-100f), 0.001f);   // 하한 아래도 0
            Assert.AreEqual(1f, VolumeMapping.ToNormalized(0f), 0.001f);      // 0dB = 원음
        }
        [Test]
        public void NaN_값은_마이너스_80이다()
        {
            float db = VolumeMapping.ToDecibel(float.NaN);
            Assert.AreEqual(-80f, db, 0.001f);
        }
    }
}