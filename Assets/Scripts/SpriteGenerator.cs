using UnityEngine;
using System.IO;

public class SpriteGenerator : MonoBehaviour
{
    [ContextMenu("Generate Black Mage Sprite")]
    void GenerateBlackMageSprite()
    {
        int size = 64; // Larger for better quality
        Texture2D texture = new Texture2D(size, size);
        Color[] pixels = new Color[size * size];
        
        // Fill with transparent
        for (int i = 0; i < pixels.Length; i++)
            pixels[i] = Color.clear;
        
        Color black = Color.black;
        Color blue = new Color(0.2f, 0.3f, 0.8f);
        Color yellow = new Color(1f, 0.9f, 0.2f);
        
        // Scale up the 16x16 design to 64x64
        int scale = 4;
        
        // Wizard hat (pointed and centered)
        DrawScaledPixel(pixels, size, 8, 15, yellow, scale); // Sharp centered point
        DrawScaledPixel(pixels, size, 7, 14, black, scale);
        DrawScaledPixel(pixels, size, 8, 14, yellow, scale);
        DrawScaledPixel(pixels, size, 9, 14, black, scale);
        DrawScaledPixel(pixels, size, 5, 13, black, scale);
        DrawScaledPixel(pixels, size, 6, 13, yellow, scale);
        DrawScaledPixel(pixels, size, 7, 13, yellow, scale);
        DrawScaledPixel(pixels, size, 8, 13, yellow, scale);
        DrawScaledPixel(pixels, size, 9, 13, black, scale);
        DrawScaledPixel(pixels, size, 5, 12, black, scale);
        DrawScaledPixel(pixels, size, 6, 12, yellow, scale);
        DrawScaledPixel(pixels, size, 7, 12, yellow, scale);
        DrawScaledPixel(pixels, size, 8, 12, yellow, scale);
        DrawScaledPixel(pixels, size, 9, 12, yellow, scale);
        DrawScaledPixel(pixels, size, 10, 12, black, scale);
        // Hat brim
        DrawScaledPixel(pixels, size, 4, 11, black, scale);
        for (int x = 5; x <= 10; x++)
            DrawScaledPixel(pixels, size, x, 11, yellow, scale);
        DrawScaledPixel(pixels, size, 11, 11, black, scale);
        
        // Face (all black with glowing eyes)
        for (int y = 8; y <= 10; y++)
        {
            for (int x = 5; x <= 10; x++)
            {
                if (x == 5 || x == 10) DrawScaledPixel(pixels, size, x, y, black, scale);
                else if ((x == 6 || x == 9) && y == 9) DrawScaledPixel(pixels, size, x, y, yellow, scale);
                else DrawScaledPixel(pixels, size, x, y, black, scale);
            }
        }
        
        // Hands
        Color skin = new Color(0.8f, 0.6f, 0.4f);
        DrawScaledPixel(pixels, size, 6, 6, skin, scale); // Left hand
        DrawScaledPixel(pixels, size, 12, 7, skin, scale); // Right hand holding staff
        
        // Brown wooden staff
        Color darkBrown = new Color(0.4f, 0.2f, 0.1f);
        Color lightBrown = new Color(0.6f, 0.4f, 0.2f);
        
        // Staff shaft
        for (int y = 1; y <= 9; y++)
        {
            DrawScaledPixel(pixels, size, 13, y, y % 2 == 0 ? darkBrown : lightBrown, scale);
        }
        
        // Staff top (filled spiral design)
        DrawScaledPixel(pixels, size, 11, 10, lightBrown, scale);
        DrawScaledPixel(pixels, size, 12, 10, darkBrown, scale);
        DrawScaledPixel(pixels, size, 13, 10, lightBrown, scale);
        DrawScaledPixel(pixels, size, 14, 10, darkBrown, scale);
        DrawScaledPixel(pixels, size, 11, 11, darkBrown, scale);
        DrawScaledPixel(pixels, size, 12, 11, lightBrown, scale);
        DrawScaledPixel(pixels, size, 13, 11, darkBrown, scale);
        DrawScaledPixel(pixels, size, 14, 11, lightBrown, scale);
        DrawScaledPixel(pixels, size, 12, 12, lightBrown, scale);
        DrawScaledPixel(pixels, size, 13, 12, darkBrown, scale);
        
        // Blue robe body
        for (int y = 1; y <= 7; y++)
        {
            for (int x = 4; x <= 11; x++)
            {
                if (x == 4 || x == 11) DrawScaledPixel(pixels, size, x, y, black, scale);
                else DrawScaledPixel(pixels, size, x, y, blue, scale);
            }
        }
        
        // Bottom of robe
        for (int x = 5; x <= 10; x++)
            DrawScaledPixel(pixels, size, x, 0, black, scale);
        
        texture.SetPixels(pixels);
        texture.filterMode = FilterMode.Point;
        texture.Apply();
        
        // Save as PNG
        byte[] pngData = texture.EncodeToPNG();
        string path = Path.Combine(Application.dataPath, "Sprites", "BlackMage.png");
        
        // Create directory if it doesn't exist
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        
        File.WriteAllBytes(path, pngData);
        
        Debug.Log($"Black Mage sprite saved to: {path}");
        
#if UNITY_EDITOR
        UnityEditor.AssetDatabase.Refresh();
#endif
    }
    
    void DrawScaledPixel(Color[] pixels, int textureSize, int x, int y, Color color, int scale)
    {
        for (int sy = 0; sy < scale; sy++)
        {
            for (int sx = 0; sx < scale; sx++)
            {
                int pixelX = x * scale + sx;
                int pixelY = y * scale + sy;
                
                if (pixelX >= 0 && pixelX < textureSize && pixelY >= 0 && pixelY < textureSize)
                    pixels[pixelY * textureSize + pixelX] = color;
            }
        }
    }
}