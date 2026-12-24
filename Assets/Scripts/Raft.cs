using System;
using UnityEngine;

// Rakit di kanal. Berjalan selama Kindler berdiri di atasnya, dan menunggu di depan pintu air yang masih tertutup.
// Kalau ditinggal, ia kembali menjemput.
[RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
public class Raft : MonoBehaviour
{
    [Serializable]
    private struct Stop
    {
        public float x;   // tengah rakit saat berhenti
        public Door gate;
    }

    [SerializeField] private Transform player;
    [SerializeField] private float endX;
    [SerializeField] private Stop[] stops;
    [SerializeField] private float speed = 3.2f;
    [SerializeField] private float returnSpeed = 7f;
    [SerializeField] private float rideMemory = 0.15f; // lompatan kecil tidak menghentikannya
    [SerializeField] private float leaveDistance = 4.5f;

    private Rigidbody2D body;
    private Collider2D deck;
    private float startX;
    private float rideTimer;
    private bool isReturning;

    public Vector2 Velocity => body.linearVelocity;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        deck = GetComponent<Collider2D>();
        startX = transform.position.x;
    }

    private void OnCollisionStay2D(Collision2D collision)
    {
        bool isOnDeck = collision.collider.bounds.min.y > deck.bounds.max.y - 0.1f;
        if (isOnDeck && collision.collider.TryGetComponent(out KindlerMovement _)) rideTimer = rideMemory;
    }

    private void FixedUpdate()
    {
        rideTimer -= Time.fixedDeltaTime;
        body.linearVelocity = Vector2.right * NextSpeed();
    }

    private float NextSpeed()
    {
        float x = body.position.x;
        if (rideTimer > 0f)
        {
            isReturning = false;
            return x < Limit() ? speed : 0f;
        }

        // Ditinggal di belakang: kembali sampai ke dermaga. Tidak boleh berhenti di tengah jalan,
        // karena dari dermaga jaraknya terlalu jauh untuk dilompati.
        if (player.position.x < x - leaveDistance) isReturning = true;
        if (x <= startX) isReturning = false;
        return isReturning ? -returnSpeed : 0f;
    }

    private float Limit()
    {
        foreach (Stop stop in stops)
        {
            if (!stop.gate.IsOpen) return stop.x;
        }

        return endX;
    }
}
