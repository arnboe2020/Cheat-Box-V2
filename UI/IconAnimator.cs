using UnityEngine;
using UnityEngine.UI;

namespace BetterCheatBoxNamespace.UI
{
    /// <summary>
    /// Animates the mod icon hue inside the MSCLoader mod list.
    /// </summary>
    public class IconAnimator : MonoBehaviour
    {
        private Transform menuTransform;
        private Texture2D editedTexture;
        private Color32[] iconPixels;
        private int frameSkipCounter = -1;
        private const float HueShiftSpeed = 0.01f;

        public void Awake()
        {
            Text text = transform.GetChild(3)?.GetChild(0)?.GetChild(0)?.GetComponent<Text>();
            RawImage rawImage = transform.GetChild(0)?.GetChild(0)?.GetComponent<RawImage>();

            if (text == null || text.text != "Cheat Box V2" ||
                (menuTransform = transform.parent?.parent?.parent) == null ||
                rawImage == null ||
                (editedTexture = rawImage.texture as Texture2D) == null)
            {
                Destroy(this);
                return;
            }

            iconPixels = editedTexture.GetPixels32(0);
        }

        public void Update()
        {
            if (menuTransform == null || editedTexture == null || iconPixels == null)
                return;

            if (menuTransform.localPosition.x < Screen.width * 0.5f)
            {
                if (++frameSkipCounter <= 3)
                    return;

                frameSkipCounter = 0;

                for (int i = 0; i < iconPixels.Length; i++)
                {
                    byte r = iconPixels[i].r;
                    byte g = iconPixels[i].g;
                    byte b = iconPixels[i].b;

                    bool redOverGreen = r > g;
                    bool redOverBlue = r > b;
                    bool greenOverBlue = g > b;

                    byte min = !redOverGreen ? (!redOverBlue ? r : b) : (!greenOverBlue ? g : b);
                    byte max = redOverGreen ? (redOverBlue ? r : b) : (greenOverBlue ? g : b);

                    if (max == min)
                        continue;

                    float invSaturation = min / (float)max;
                    float range = max - min;
                    float baseHue = (redOverGreen && redOverBlue)
                        ? ((greenOverBlue ? 0f : 6f) + (g - b) / range)
                        : (greenOverBlue ? (2f + (b - r) / range) : (4f + (r - g) / range));

                    float hue = (baseHue + HueShiftSpeed) % 6f;

                    switch ((byte)hue)
                    {
                        case 0:
                            iconPixels[i] = new Color32(max, (byte)(max * (hue + invSaturation - hue * invSaturation)), min, 0xff);
                            break;
                        case 1:
                            hue -= 1f;
                            iconPixels[i] = new Color32((byte)(max * (1f - hue + hue * invSaturation)), max, min, 0xff);
                            break;
                        case 2:
                            hue -= 2f;
                            iconPixels[i] = new Color32(min, max, (byte)(max * (hue + invSaturation - hue * invSaturation)), 0xff);
                            break;
                        case 3:
                            hue -= 3f;
                            iconPixels[i] = new Color32(min, (byte)(max * (1f - hue + hue * invSaturation)), max, 0xff);
                            break;
                        case 4:
                            hue -= 4f;
                            iconPixels[i] = new Color32((byte)(max * (hue + invSaturation - hue * invSaturation)), min, max, 0xff);
                            break;
                        default:
                            hue -= 5f;
                            iconPixels[i] = new Color32(max, min, (byte)(max * (1f - hue + hue * invSaturation)), 0xff);
                            break;
                    }
                }

                editedTexture.SetPixels32(iconPixels, 0);
                editedTexture.Apply();
            }
            else if (frameSkipCounter >= 0)
            {
                Destroy(this);
            }
        }
    }
}
