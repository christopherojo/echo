#ifndef ECHO_TORN_INCLUDED
#define ECHO_TORN_INCLUDED

// The double's picture tears while the world loses hold of it (DoubleGlitch sets it by property block): uneven slices are missing from
// the body, and a figure of light shows only those, a little beside it.
// torn: x the share of slices, y which ones, z slices for each metre, w 0 for the body and 1 for what stands beside it. x = 0: whole.
void ClipTorn(float3 positionWS, float4 torn)
{
    UNITY_BRANCH
    if (torn.x > 0)
    {
        float slice = floor(positionWS.y * torn.z + sin(positionWS.y * 6.3 + torn.y) * 0.7 + torn.y);
        float at = frac(sin(slice * 12.9898 + torn.y * 0.713) * 43758.5453);
        clip(torn.w > 0.5 ? torn.x - at - 0.0001 : at - torn.x);
    }
}

#endif
