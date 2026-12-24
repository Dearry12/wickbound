using System;
using UnityEngine;

// Rekaman satu gerakan Kindler: letak semua bagian gambarnya di setiap saat, dan tombol yang ditekan.
// Diputar lagi sebagai Echo, bayangan lilin dari Kindler terdahulu.
public class EchoClip : ScriptableObject
{
    [Serializable]
    public struct Part
    {
        public Sprite sprite;
        public Vector2 position; // dari titik awal gerakan
        public float angle;
        public Vector2 scale;
        public int order;
    }

    [Serializable]
    public struct Frame
    {
        public Part[] parts;
        public Vector2 root; // letak Kindler, dari titik awal gerakan
        public int buttons; // satu bit untuk setiap GameAction
    }

    public float frameTime = 0.05f;
    public Frame[] frames;

    public float Length => frames.Length * frameTime;

    public Frame At(float time) => frames[Mathf.Clamp((int)(time / frameTime), 0, frames.Length - 1)];

    public static bool IsHeld(Frame frame, GameAction action) => (frame.buttons & (1 << (int)action)) != 0;
}
