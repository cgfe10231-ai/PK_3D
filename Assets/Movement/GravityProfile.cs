using System;
using UnityEngine;

[Serializable]
public struct GravityProfile
{
    [Min(0f)]
    public float accelerationScale;

    [Min(0f)]
    public float velocityScale;

    public static GravityProfile Default => new GravityProfile
    {
        accelerationScale = 1f,
        velocityScale = 1f
    };

    public static GravityProfile Zero => new GravityProfile
    {
        accelerationScale = 0f,
        velocityScale = 0f
    };
}