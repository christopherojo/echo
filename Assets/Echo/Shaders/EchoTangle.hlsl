// The Lost Valley's violet haze (ValleyMorning sets it): the land under it has lost most of its colour.
// Around each cleared spot (xyz) they are back as far as its reach (w). Only materials with _Tangled above 0 take part.
#ifndef ECHO_TANGLE
#define ECHO_TANGLE

#define ECHO_CLEAR 6
#define ECHO_TANGLE_KEEP 0.62
half4 _EchoTangle;
float4 _EchoClear[ECHO_CLEAR];
float _EchoClearCount;

half3 Tangle(half3 color, float3 positionWS, half share)
{
    share *= _EchoTangle.a;
    UNITY_BRANCH
    if (share <= 0)
    {
        return color;
    }

    float swell = sin(positionWS.x * 0.23 + _Time.y * 0.3) * sin(positionWS.z * 0.19 - _Time.y * 0.22);
    float ragged = sin(positionWS.x * 0.9 + positionWS.z * 0.5) * sin(positionWS.z * 0.8 - positionWS.x * 0.35);
    half clear = 0;
    for (int i = 0; i < min(ECHO_CLEAR, (int)_EchoClearCount); i++)
    {
        float3 off = positionWS - _EchoClear[i].xyz;
        off.y *= 0.5;
        clear = max(clear, saturate((_EchoClear[i].w + swell * 1.8 + ragged * 0.7 - length(off)) * 0.22));
    }

    // A good half of its own colour is left. Shade sinks into deep violet; what the sun still finds stays pale and a little warm.
    half light = dot(color, half3(0.3, 0.59, 0.11));
    half3 worn = lerp(light.xxx, color, ECHO_TANGLE_KEEP);
    half3 deep = _EchoTangle.rgb * _EchoTangle.rgb * half3(0.95, 0.8, 1.05);
    half3 warm = lerp(_EchoTangle.rgb, half3(1.12, 1, 0.98), 0.62);
    half3 lost = worn * (light < 0.4 ? lerp(deep, _EchoTangle.rgb, smoothstep(0, 0.4, light)) : lerp(_EchoTangle.rgb, warm, smoothstep(0.4, 0.85, light)));
    // What has come back is a little warmer and richer than anything else: the morning is on it.
    half3 woken = max(0, lerp(light.xxx, color, 1.32)) * half3(1.09, 1.03, 0.9);
    // Where the haze ends it burns off, pale.
    half edge = clear * (1 - clear) * 4;
    return lerp(color, lerp(lost, woken, clear), share) + _EchoTangle.rgb * (edge * edge * 0.16 * share);
}
#endif
