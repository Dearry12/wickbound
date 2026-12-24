using System;
using UnityEngine;

// Isi halaman Moves: satu baris untuk setiap gerakan yang bisa dipelajari.
[CreateAssetMenu(menuName = "Wickbound/Move Book")]
public class MoveBook : ScriptableObject
{
    [Serializable]
    public struct Entry
    {
        public Lesson lesson;        // tampil setelah gerakan ini pernah dilakukan
        public TextId title;
        public TextId use;           // satu kalimat kegunaannya
        public GameAction[] buttons;
        public EchoClip echo;        // peragaannya
    }

    public Entry[] entries;
}
