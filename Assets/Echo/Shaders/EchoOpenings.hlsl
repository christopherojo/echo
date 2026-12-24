// The light inside a boss (docs/design/WHERE_TO_HIT.md): it gets out where a blow counts, and a blow on a shield sends a ring along it.
// BossHitZones fills these by property block; everything else in the game leaves them at 0 and pays for one branch.
// A shader that includes this names the same values in its own UnityPerMaterial block, before the include.
#ifndef ECHO_OPENINGS_INCLUDED
#define ECHO_OPENINGS_INCLUDED

float3 EchoTurned(float3 way, float4 turn)
{
    return way + 2.0 * cross(turn.xyz, cross(turn.xyz, way) + turn.w * way);
}

float3 EchoScatter(float3 cell)
{
    cell = frac(cell * float3(0.1031, 0.1030, 0.0973));
    cell += dot(cell, cell.yxz + 33.33);
    return frac((cell.xxy + cell.yxx) * cell.zyx);
}

// How far it is to the nearest seam between two pieces of a broken shell, in pieces. "piece" is 0 to 1, one value for each piece.
float EchoSeam(float3 at, out float piece)
{
    float3 cell = floor(at), within = at - cell, nearest = 0;
    float first = 8, second = 8;
    for (int i = 0; i < 27; i++)
    {
        float3 next = float3(i % 3, (i / 3) % 3, i / 9) - 1.0;
        float3 to = next + EchoScatter(cell + next) - within;
        float far = dot(to, to);
        if (far < first)
        {
            second = first;
            first = far;
            nearest = cell + next;
        }
        else
        {
            second = min(second, far);
        }
    }

    piece = EchoScatter(nearest + 7.0).x;
    return sqrt(second) - sqrt(first);
}

// One open part. Its light falls on the plates around it and shines through the seams between them, which run outward from it. Wide open, the
// plates nearest to it go dark, like the crust over embers: so the light stands out on a white boss as well as on a black one. All in flat
// steps. The frame of a boss's own core (_OpenShare.w, a share of the reach) stays clear of seams.
half3 EchoShine(half3 color, float3 positionWS, float4 part, float4 turn, half share, half wide)
{
    float3 off = (positionWS - part.xyz) / max(part.w, 0.001);
    float far = length(off);
    UNITY_BRANCH
    if (share <= 0.001 || far >= 1)
    {
        return color;
    }

    float piece;
    float seam = EchoSeam(EchoTurned(off, turn) * (_OpenCracks.x / (far + 0.3)), piece);
    half close = 1.0 - far, on = close + (piece - 0.5) * 0.3, there = saturate(share * 1.15);
    half3 light = _OpenLight.rgb, soft = lerp(light, half3(1, 1, 1), 0.4), hot = lerp(light, half3(1, 1, 1), 0.25 + 0.45 * close) * (0.7 + 0.6 * share);
    half clear = smoothstep(_OpenShare.w, _OpenShare.w + 0.03, far);

    color = lerp(color, color * soft + light * 0.22, smoothstep(0.12, 0.16, on) * there);
    color = lerp(color, color * soft * 0.13 + light * 0.02, smoothstep(0.28, 0.32, on) * 0.95 * wide * clear);
    color += light * (0.3 * there * (1.0 - clear));

    half gape = _OpenCracks.y * lerp(0.2, 1.0, wide) * (saturate(close * 1.4) + 0.5 * close * close) * clear;
    return lerp(color, hot, (1.0 - smoothstep(gape * 0.7, gape + 0.001, seam)) * there);
}

// The ring that runs along a shield from where it was struck: x its bright front with what fades behind it, y a dark edge ahead of it, for white plates.
half2 EchoRing(float3 positionWS, float4 ring, half share)
{
    half behind = (ring.w - distance(positionWS, ring.xyz)) / max(_RingShare.z, 0.001);
    half front = step(0, behind) * (behind < 0.5 ? 1.0 : 0.35 * saturate(1.0 - behind * 0.5));
    return share * half2(front, step(-0.4, behind) * step(behind, 0));
}

half3 EchoRung(half3 color, float3 positionWS)
{
    UNITY_BRANCH
    if (_RingShare.x + _RingShare.y > 0)
    {
        half2 ring = saturate(max(EchoRing(positionWS, _RingA, _RingShare.x), EchoRing(positionWS, _RingB, _RingShare.y)));
        color = lerp(lerp(color, _RingLight.rgb * 0.12, ring.y), _RingLight.rgb, ring.x);
    }

    return color;
}

// For what is painted: the light of both open parts, then the rings.
half3 EchoOpened(half3 color, float3 positionWS)
{
    UNITY_BRANCH
    if (_OpenShare.x + _OpenShare.y > 0)
    {
        color = EchoShine(color, positionWS, _OpenA, _OpenTurnA, _OpenShare.x, _OpenCracks.z);
        color = EchoShine(color, positionWS, _OpenB, _OpenTurnB, _OpenShare.y, _OpenCracks.w);
    }

    return EchoRung(color, positionWS);
}

// For what shines by itself: the light in an open part swells with it and is dull while it is shut. Eyes and the like, further off, stay as they are.
half3 EchoCore(half3 color, float3 positionWS)
{
    color = EchoRung(color, positionWS);
    UNITY_BRANCH
    if (_OpenShare.z <= 0)
    {
        return color;
    }

    half a = length(positionWS - _OpenA.xyz) / max(_OpenA.w, 0.001), b = length(positionWS - _OpenB.xyz) / max(_OpenB.w, 0.001);
    half share = a < b ? _OpenShare.x : _OpenShare.y;
    half within = 1.0 - smoothstep(0.55, 0.7, min(a, b));
    half3 open = lerp(color, half3(1, 1, 1), saturate(share * 0.3)) * (1.0 + 0.7 * share);
    return lerp(color, lerp(color * (1.0 - _OpenShare.z), open, saturate(share * 1.6)), within);
}
#endif
