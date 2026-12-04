using LoggerEngine;
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UIElements;

namespace UI.Elements.Icon
{
#if UNITY_2021_1_OR_NEWER
    [UxmlElement]
#endif
    public partial class Icon : VisualElement
    {
        private static readonly Dictionary<string, Task<byte[]>> s_ImageCache = new Dictionary<string, Task<byte[]>>();

        private Texture2D m_IconTexture;
        
#if UNITY_2021_1_OR_NEWER
        [UxmlAttribute("url")]
#endif
        private string m_CurrentUrl;
        
        private int m_IconWidth = 64;
        private int m_IconHeight = 64;
        
#if UNITY_2021_1_OR_NEWER
        [UxmlAttribute("size")]
#endif
        private int m_Size = 64;
        
#if UNITY_2021_1_OR_NEWER
        [UxmlAttribute("filter-mode")]
#endif
        private FilterMode m_FilterMode = FilterMode.Bilinear;
        
#if UNITY_2021_1_OR_NEWER
        [UxmlAttribute("convert-white")]
#endif
        private bool m_ConvertWhite;
        
        private Color32[] m_OriginalPixels;
        private int m_OriginalWidth;
        private int m_OriginalHeight;

#if !UNITY_2021_1_OR_NEWER
        public new class UxmlFactory : UxmlFactory<Icon, UxmlTraits> { }

        public new class UxmlTraits : VisualElement.UxmlTraits
        {
            private UxmlStringAttributeDescription m_IconUrl = new UxmlStringAttributeDescription { name = "url", defaultValue = "" };
            private UxmlIntAttributeDescription m_Size = new UxmlIntAttributeDescription { name = "size", defaultValue = 64 };
            private UxmlEnumAttributeDescription<FilterMode> m_FilterMode = new UxmlEnumAttributeDescription<FilterMode> { name = "filter-mode", defaultValue = FilterMode.Bilinear };
            private UxmlBoolAttributeDescription m_ConvertWhite = new UxmlBoolAttributeDescription { name = "convert-white", defaultValue = false };

            public override void Init(VisualElement ve, IUxmlAttributes bag, CreationContext cc)
            {
                var icon = ve as Icon;
                
                string iconUrl = m_IconUrl.GetValueFromBag(bag, cc);
                int iconSize = m_Size.GetValueFromBag(bag, cc);
                FilterMode filterMode = m_FilterMode.GetValueFromBag(bag, cc);
                bool convertWhite = m_ConvertWhite.GetValueFromBag(bag, cc);
                
                icon.filterMode = filterMode;
                icon.size = iconSize;
                icon.convertWhite = convertWhite;
                
                if (!string.IsNullOrEmpty(iconUrl))
                {
                    icon.LoadIconFromUrl(iconUrl);
                }
                
                base.Init(ve, bag, cc);
            }
        }
#endif

        public Icon()
        {
            style.width = m_Size;
            style.height = m_Size;
            RegisterCallback<DetachFromPanelEvent>(OnDetachedFromPanel);
        }

        public int size
        {
            get => m_Size;
            set
            {
                if (m_Size != value)
                {
                    m_Size = value;
                    m_IconWidth = value;
                    m_IconHeight = value;
                    style.width = value;
                    style.height = value;

                    // Si hay una URL cargada, recargar con el nuevo tamaño
                    if (!string.IsNullOrEmpty(m_CurrentUrl))
                    {
                        ReloadCurrentIcon();
                    }
                }
            }
        }

        public FilterMode filterMode
        {
            get => m_FilterMode;
            set
            {
                if (m_FilterMode != value)
                {
                    m_FilterMode = value;
                    // Aplicar el filterMode a la textura actual si existe
                    if (m_IconTexture != null)
                    {
                        m_IconTexture.filterMode = m_FilterMode;
                    }
                }
            }
        }

        public bool convertWhite
        {
            get => m_ConvertWhite;
            set
            {
                if (m_ConvertWhite != value)
                {
                    m_ConvertWhite = value;
                    if (m_IconTexture != null)
                    {
                        if (m_ConvertWhite)
                        {
                            ApplySoftColorIfSolid(m_IconTexture);
                        }
                        else
                        {
                            RestoreOriginalTexture(m_IconTexture);
                        }
                        ApplyTextureToElement();
                    }
                }
            }
        }

        public void LoadIconFromUrl(string dataUrl)
        {
            if (string.IsNullOrEmpty(dataUrl))
                return;

            // Evitar recargar la misma URL
            if (m_CurrentUrl == dataUrl)
                return;

            // Limpiar textura anterior antes de cargar una nueva
            CleanupCurrentTexture();
            
            m_CurrentUrl = dataUrl;

            if (dataUrl.StartsWith("data:image"))
            {
                LoadFromDataUri(dataUrl);
            }
            else
            {
                LoadFromRemoteUrl(dataUrl);
            }
        }

        private void ReloadCurrentIcon()
        {
            if (string.IsNullOrEmpty(m_CurrentUrl))
                return;

            CleanupCurrentTexture();

            if (m_CurrentUrl.StartsWith("data:image"))
            {
                LoadFromDataUri(m_CurrentUrl);
            }
            else
            {
                LoadFromRemoteUrl(m_CurrentUrl);
            }
        }

        private void LoadFromDataUri(string dataUrl)
        {
            try
            {
                // Parse: data:[tipo];base64,<base64data>
                // Ejemplo: data:image/png;base64,iVBORw0K...
                int commaIndex = dataUrl.IndexOf(',');
                if (commaIndex == -1)
                {
                    DebugClient.LogError("Invalid data URI format: missing comma separator");
                    return;
                }

                string base64Data = dataUrl.Substring(commaIndex + 1).Trim();
                
                if (string.IsNullOrEmpty(base64Data))
                {
                    DebugClient.LogError("Invalid data URI format: empty base64 data");
                    return;
                }

                byte[] imageData = Convert.FromBase64String(base64Data);

                m_IconTexture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                if (!m_IconTexture.LoadImage(imageData))
                {
                    DebugClient.LogError("Failed to load image from base64 data");
                    Texture2D.Destroy(m_IconTexture);
                    m_IconTexture = null;
                    return;
                }
                
                m_IconTexture.filterMode = m_FilterMode;

                CacheOriginalPixels(m_IconTexture);
                ApplySoftColorIfSolid(m_IconTexture);
                ApplyTextureToElement();
            }
            catch (Exception e)
            {
                DebugClient.LogError($"Error loading icon from data URI: {e.Message}");
            }
        }

        private void LoadFromRemoteUrl(string remoteUrl)
        {
            _ = LoadTextureAsync(remoteUrl);
        }

        private async Task LoadTextureAsync(string url)
        {
            try
            {
                byte[] imageData = await GetImageBytesAsync(url);

                // La URL cambió o el elemento se desconectó mientras se cargaba
                if (imageData == null || m_CurrentUrl != url)
                    return;

                CleanupCurrentTexture();

                m_IconTexture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                if (!m_IconTexture.LoadImage(imageData))
                {
                    DebugClient.LogError($"Failed to load image from URL: {url}");
                    CleanupCurrentTexture();
                    return;
                }

                m_IconTexture.filterMode = m_FilterMode;
                CacheOriginalPixels(m_IconTexture);
                ApplySoftColorIfSolid(m_IconTexture);
                ApplyTextureToElement();
            }
            catch (Exception e)
            {
                DebugClient.LogError($"Error loading texture from URL: {e.Message}");
            }
        }

        private static Task<byte[]> GetImageBytesAsync(string url)
        {
            // Reutilizar la descarga en curso o ya completada (si falló, se reintenta)
            if (s_ImageCache.TryGetValue(url, out Task<byte[]> cached) && !(cached.IsCompleted && cached.Result == null))
                return cached;

            Task<byte[]> task = FetchImageBytesAsync(url);
            s_ImageCache[url] = task;
            return task;
        }

        private static async Task<byte[]> FetchImageBytesAsync(string url)
        {
            try
            {
                string cachePath = GetCacheFilePath(url);
                string etagPath = cachePath + ".etag";
                byte[] cachedData = null;
                string cachedETag = null;

                if (File.Exists(cachePath))
                {
                    cachedData = File.ReadAllBytes(cachePath);
                    if (File.Exists(etagPath))
                    {
                        cachedETag = File.ReadAllText(etagPath);
                    }
                }

                using (UnityWebRequest www = UnityWebRequest.Get(url))
                {
                    // Revalidar con el servidor: si el icono no cambió responde 304 sin cuerpo
                    if (!string.IsNullOrEmpty(cachedETag))
                    {
                        www.SetRequestHeader("If-None-Match", cachedETag);
                    }

                    var operation = www.SendWebRequest();
                    while (!operation.isDone)
                    {
                        await Task.Delay(10);
                    }

                    if (cachedData != null && www.responseCode == 304)
                    {
                        return cachedData;
                    }

                    if (www.result != UnityWebRequest.Result.Success)
                    {
                        // Sin conexión o error del servidor: usar la copia en caché si existe
                        if (cachedData != null)
                        {
                            return cachedData;
                        }

                        DebugClient.LogError($"Error loading texture: {www.error}");
                        return null;
                    }

                    byte[] data = www.downloadHandler.data;

                    try
                    {
                        Directory.CreateDirectory(Path.GetDirectoryName(cachePath));
                        File.WriteAllBytes(cachePath, data);

                        string etag = www.GetResponseHeader("ETag");
                        if (!string.IsNullOrEmpty(etag))
                        {
                            File.WriteAllText(etagPath, etag);
                        }
                        else if (File.Exists(etagPath))
                        {
                            File.Delete(etagPath);
                        }
                    }
                    catch (Exception e)
                    {
                        DebugClient.LogError($"Error saving icon to cache: {e.Message}");
                    }

                    return data;
                }
            }
            catch (Exception e)
            {
                DebugClient.LogError($"Error loading texture from URL: {e.Message}");
                return null;
            }
        }

        private static string GetCacheFilePath(string url)
        {
            return Path.Combine(Application.temporaryCachePath, "IconCache", Hash128.Compute(url).ToString());
        }

        public static void ClearCache()
        {
            s_ImageCache.Clear();

            string cacheDirectory = Path.Combine(Application.temporaryCachePath, "IconCache");
            if (Directory.Exists(cacheDirectory))
            {
                Directory.Delete(cacheDirectory, true);
            }
        }

        private void CacheOriginalPixels(Texture2D texture)
        {
            if (texture == null)
                return;

            m_OriginalWidth = texture.width;
            m_OriginalHeight = texture.height;
            m_OriginalPixels = texture.GetPixels32();
        }

        private void RestoreOriginalTexture(Texture2D texture)
        {
            if (texture == null || m_OriginalPixels == null || m_OriginalPixels.Length == 0)
                return;

            if (texture.width != m_OriginalWidth || texture.height != m_OriginalHeight)
                return;

            texture.SetPixels32(m_OriginalPixels);
            texture.Apply();
        }

        private void ApplySoftColorIfSolid(Texture2D texture)
        {
            if (texture == null || !m_ConvertWhite)
                return;

            var pixels = texture.GetPixels32();
            if (pixels == null || pixels.Length == 0)
                return;

            for (int i = 0; i < pixels.Length; i++)
            {
                byte alpha = pixels[i].a;
                pixels[i].r = 255;
                pixels[i].g = 255;
                pixels[i].b = 255;
                pixels[i].a = alpha;
            }

            texture.SetPixels32(pixels);
            texture.Apply();
        }

        private void ApplyTextureToElement()
        {
            if (m_IconTexture != null)
            {
                style.backgroundImage = m_IconTexture;
                style.width = m_IconWidth;
                style.height = m_IconHeight;
            }
        }

        private void CleanupCurrentTexture()
        {
            if (m_IconTexture != null)
            {
                DebugClient.Log($"Icon Destroying texture for URL: {m_CurrentUrl}");

#if UNITY_EDITOR
                Texture2D.DestroyImmediate(m_IconTexture);
#else
                Texture2D.Destroy(m_IconTexture);
#endif
                m_IconTexture = null;
            }

            m_OriginalPixels = null;
            m_OriginalWidth = 0;
            m_OriginalHeight = 0;
        }

        private void OnDetachedFromPanel(DetachFromPanelEvent evt)
        {
            DebugClient.Log($"Cleaned Icon");

            // Limpiar referencias cuando se destruye el elemento
            CleanupCurrentTexture();
            m_CurrentUrl = null;
        }
    }
}