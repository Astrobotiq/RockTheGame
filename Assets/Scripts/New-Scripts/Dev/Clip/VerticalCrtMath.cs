using UnityEngine;

namespace New_Scripts.Dev.Clip
{
    /// <summary>
    /// Dikey klip kamerasının CRT piksel çözünürlüğü (saf hesap). Amaç: dikey kadrajdaki CRT pikseli yataydakiyle aynı
    /// en-boy oranında ve dünyada aynı boyda olsun. Piksel sayısı görüş alanı ile orantılı büyür:
    /// x = ana.x * (2·dikeyOrtho·dikeyAspect) / (2·anaOrtho·anaAspect), y = ana.y * dikeyOrtho / anaOrtho.
    /// </summary>
    public static class VerticalCrtMath
    {
        public static Vector2 PixelResolution(Vector2 mainRes, float mainOrtho, float mainAspect, float vertOrtho, float vertAspect)
        {
            float mainWidth = 2f * mainOrtho * mainAspect;
            float vertWidth = 2f * vertOrtho * vertAspect;
            if (mainOrtho <= 0f || mainWidth <= 0f) return mainRes;
            return new Vector2(mainRes.x * vertWidth / mainWidth, mainRes.y * vertOrtho / mainOrtho);
        }
    }
}
