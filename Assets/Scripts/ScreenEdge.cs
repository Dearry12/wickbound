using UnityEngine;

// Menjaga tulisan di dunia tetap utuh di layar, juga saat kamera berhenti di tepi ruangan.
public static class ScreenEdge
{
    private const float Margin = 0.5f;
    private const float PixelsPerUnit = 32f;

    // Titik yang sama, digeser ke samping secukupnya, lalu dibulatkan ke piksel supaya hurufnya tajam.
    public static Vector3 KeepInside(Vector2 position, float halfWidth)
    {
        Camera view = Camera.main;
        float room = Mathf.Max(0f, view.orthographicSize * view.aspect - halfWidth - Margin);
        float center = view.transform.position.x;
        float x = Mathf.Clamp(position.x, center - room, center + room);
        return new Vector3(Mathf.Round(x * PixelsPerUnit) / PixelsPerUnit, Mathf.Round(position.y * PixelsPerUnit) / PixelsPerUnit, 0f);
    }
}
