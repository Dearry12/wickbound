using System;

public enum WickState { Fading, Steady, Blazing }

// Semua angka Wick di satu tempat, muncul di Inspector lewat KindlerWick.
[Serializable]
public class WickTuning
{
    public float max = 100f;
    public float fadingBelow = 25f;
    public float blazingFrom = 70f;
    public float dashCost = 15f;
    public float strikeGain = 6f;
    public float fadingStrikeMultiplier = 2f;
    public float burstGain = 35f;
    public float drainPerSecond = 2f;
    public float drainFloor = 40f;
}

// Aturan Wick murni: tidak mengenal scene, input, atau cahaya, sehingga mudah diuji.
public class WickModel
{
    private readonly WickTuning tuning;

    public float Value { get; private set; }

    public float Normalized => Value / tuning.max;

    public WickState State
    {
        get
        {
            if (Value < tuning.fadingBelow) return WickState.Fading;
            return Value >= tuning.blazingFrom ? WickState.Blazing : WickState.Steady;
        }
    }

    public WickModel(WickTuning tuning)
    {
        this.tuning = tuning;
        Refill();
    }

    // Mengembalikan true kalau masih ada api untuk meninggalkan bara. Flash Dash tidak memakai Wick.
    public bool SpendDash(bool isFree = false)
    {
        bool leavesEmber = Value > 0f;
        if (!isFree) Add(-tuning.dashCost);
        return leavesEmber;
    }

    // isBlocked: pukulan yang memantul hanya memulihkan setengahnya.
    public void GainStrike(bool isBlocked = false)
    {
        float multiplier = State == WickState.Fading ? tuning.fadingStrikeMultiplier : 1f;
        if (isBlocked) multiplier *= 0.5f;
        Add(tuning.strikeGain * multiplier);
    }

    public void GainBurst()
    {
        Add(tuning.burstGain);
    }

    // Dibayar untuk memakai kemampuan.
    public void Spend(float amount)
    {
        Add(-amount);
    }

    // Dipakai sumber hangat di dunia, seperti suar yang sudah menyala.
    public void Warm(float amount)
    {
        Add(amount);
    }

    // Waktu hanya mengurangi Wick sampai drainFloor. Yang membawa pemain ke Fading adalah Dash.
    public void Tick(float deltaTime)
    {
        if (Value <= tuning.drainFloor) return;
        Value = Math.Max(tuning.drainFloor, Value - tuning.drainPerSecond * deltaTime);
    }

    public void Refill()
    {
        Value = tuning.max;
    }

    private void Add(float amount)
    {
        Value = Math.Min(tuning.max, Math.Max(0f, Value + amount));
    }
}