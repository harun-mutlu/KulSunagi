#ifndef KUL_VAT_ORTAK_INCLUDED
#define KUL_VAT_ORTAK_INCLUDED

// Pişirilmiş animasyon (vertex animation texture): her karenin köşe konumu/normali/teğeti dokuda.
// Doku düzeni: bir kare 'rows' satır kaplar, köşe vid -> (vid % width, kare * rows + vid / width).

TEXTURE2D(_VatPos);
TEXTURE2D(_VatNrm);
TEXTURE2D(_VatTan);
float4 _VatInfo; // x: genişlik, y: kare başına satır

UNITY_INSTANCING_BUFFER_START(VatProps)
    UNITY_DEFINE_INSTANCED_PROP(float4, _VatAnim)   // x: A karesi, y: B karesi, z: aradeğer
    UNITY_DEFINE_INSTANCED_PROP(float4, _VatTint)   // rgb: renk çarpanı
    UNITY_DEFINE_INSTANCED_PROP(float4, _VatFlash)  // rgb: eklenen parlama
UNITY_INSTANCING_BUFFER_END(VatProps)

int2 VatTexel(uint vid, float frame)
{
    uint w = (uint)_VatInfo.x;
    uint rows = (uint)_VatInfo.y;
    uint f = (uint)frame;
    return int2(vid % w, f * rows + vid / w);
}

void VatSample(uint vid, out float3 pos, out float3 nrm, out float4 tan)
{
    float4 a = UNITY_ACCESS_INSTANCED_PROP(VatProps, _VatAnim);
    int2 ta = VatTexel(vid, a.x);
    int2 tb = VatTexel(vid, a.y);
    pos = lerp(LOAD_TEXTURE2D_LOD(_VatPos, ta, 0).xyz, LOAD_TEXTURE2D_LOD(_VatPos, tb, 0).xyz, a.z);
    nrm = normalize(lerp(LOAD_TEXTURE2D_LOD(_VatNrm, ta, 0).xyz, LOAD_TEXTURE2D_LOD(_VatNrm, tb, 0).xyz, a.z) * 2.0 - 1.0);
#if defined(_NORMALMAP)
    float4 t0 = LOAD_TEXTURE2D_LOD(_VatTan, ta, 0);
    float4 t1 = LOAD_TEXTURE2D_LOD(_VatTan, tb, 0);
    tan = float4(normalize(lerp(t0.xyz, t1.xyz, a.z) * 2.0 - 1.0), t0.w > 0.5 ? 1.0 : -1.0);
#else
    tan = float4(1, 0, 0, 1);
#endif
}

#endif
