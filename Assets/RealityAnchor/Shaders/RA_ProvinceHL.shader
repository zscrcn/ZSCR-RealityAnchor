// 省份框选：读「省份编号图」的 R 通道（= 省序号 + 1）判断是不是选中省，
// 用「省份边界距离场」决定描边宽度 —— 距离场本身是连续的，双线性插值后线是顺的，
// 不会再跟着像素格子抖出一圈毛刺。
//
// 支持同时框最多 16 个省（_Index0.._Index15，每个 -100 = 空）。
//
// 线的画法：**以省界为中心**，向内向外各占 _Width 个 texel。
// 这样两个相邻的选中省，各自那半条线跨过省界接在一起，中间不会留一条灰缝；
// 单个省看上去就是一条贴着边界、粗细均匀的框线。
// _Width 是「半宽」，上限还要乘该省内部最大距离的 0.62，
// 免得甘南、陇东这种细长脖子被两侧内缘糊成一块黑。
Shader "RA/ProvinceHighlight"
{
    Properties
    {
        _MainTex ("Province ID", 2D) = "black" {}
        _DistTex ("Border Distance", 2D) = "white" {}
        _DistScale ("Distance Scale", Float) = 8
        _Index0 ("Province 0", Float) = -100
        _Index1 ("Province 1", Float) = -100
        _Index2 ("Province 2", Float) = -100
        _Index3 ("Province 3", Float) = -100
        _Index4 ("Province 4", Float) = -100
        _Index5 ("Province 5", Float) = -100
        _Index6 ("Province 6", Float) = -100
        _Index7 ("Province 7", Float) = -100
        _Index8 ("Province 8", Float) = -100
        _Index9 ("Province 9", Float) = -100
        _Index10 ("Province 10", Float) = -100
        _Index11 ("Province 11", Float) = -100
        _Index12 ("Province 12", Float) = -100
        _Index13 ("Province 13", Float) = -100
        _Index14 ("Province 14", Float) = -100
        _Index15 ("Province 15", Float) = -100
        _Color ("Outline Color", Color) = (0.05, 0.05, 0.06, 1)
        _Width ("Outline Half Width (texels)", Float) = 3.5
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        ZTest LEqual
        Cull Back

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            sampler2D _DistTex;
            float _DistScale;
            float _Index0;
            float _Index1;
            float _Index2;
            float _Index3;
            float _Index4;
            float _Index5;
            float _Index6;
            float _Index7;
            float _Index8;
            float _Index9;
            float _Index10;
            float _Index11;
            float _Index12;
            float _Index13;
            float _Index14;
            float _Index15;
            fixed4 _Color;
            float _Width;

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            v2f vert (appdata v)
            {
                v2f o;
                // 这块面跟地图面是完全共面的（地图容器 Z 缩放为 0，没法靠 local z 抬高），
                // 深度完全一样 → 和地图面互相抢像素，线就断成虚线、边上糊影。
                // 在视图空间里朝相机挪 3 毫米，稳定压在地图面之上，又不会穿到玩家身上。
                float3 vpos = UnityObjectToViewPos(v.vertex);
                vpos.z -= 0.003;
                o.pos = mul(UNITY_MATRIX_P, float4(vpos, 1.0));
                o.uv = v.uv;
                return o;
            }

            // 这个编号是不是某个选中省（idx < 0 表示那一格空着）
            float Sel (float id, float idx)
            {
                if (idx < -0.5) return 0.0;
                return (abs(id - (idx + 1.0)) < 0.5) ? 1.0 : 0.0;
            }

            float AnySel (float id)
            {
                if (id < 0.5) return 0.0;
                float s = 0.0;
                s = max(s, Sel(id, _Index0));
                s = max(s, Sel(id, _Index1));
                s = max(s, Sel(id, _Index2));
                s = max(s, Sel(id, _Index3));
                s = max(s, Sel(id, _Index4));
                s = max(s, Sel(id, _Index5));
                s = max(s, Sel(id, _Index6));
                s = max(s, Sel(id, _Index7));
                s = max(s, Sel(id, _Index8));
                s = max(s, Sel(id, _Index9));
                s = max(s, Sel(id, _Index10));
                s = max(s, Sel(id, _Index11));
                s = max(s, Sel(id, _Index12));
                s = max(s, Sel(id, _Index13));
                s = max(s, Sel(id, _Index14));
                s = max(s, Sel(id, _Index15));
                return s;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                // R = 本省编号，G = 隔一道省界、对面那一侧是哪个省（烘焙时算好，斜边也不会漏）
                float2 idc = tex2D(_MainTex, i.uv).rg * 255.0;
                float id = idc.r;
                float other = idc.g;

                // 到最近省界的距离，单位 texel（省界两侧都算，所以线可以压在界上）
                float4 dtex = tex2D(_DistTex, i.uv);
                float dist = dtex.r * 255.0 / max(_DistScale, 0.0001);
                // 这个省内部最粗能画多宽（细长/小省会收细，避免糊成黑疙瘩）
                float cap = dtex.g * 255.0 / max(_DistScale, 0.0001);

                // 线主要画在选中省自己这一侧（w 宽），只往对面探 2 texel 收个口：
                // 这样既不会把线糊到邻省身上，也绕开了"界外那几格编号不一定是选中省"的坑。
                float w = min(_Width, cap * 0.95);
                float ownSel = AnySel(id);
                float othSel = AnySel(other);
                float lim = (ownSel > 0.5) ? ((othSel > 0.5) ? w * 0.45 : w) : ((othSel > 0.5) ? w * 0.45 : 3.5);

                // 以省界为中心、两侧各画一半，两个相邻选中省在界上接住、不留灰缝。
                // 省界上那一两格像素本身常被判给"对面那个省"，只按 r 判会在这条界上漏出一条亮缝，
                // 所以再看 g（烘焙好的"界对面是哪省"），再补一圈 1 texel 的邻域（点采样，取的是整格真值，不会花）。
                float on = max(AnySel(id), AnySel(other));
                float2 tx1 = _MainTex_TexelSize.xy;
                on = max(on, AnySel(tex2D(_MainTex, i.uv + float2( tx1.x, 0)).r * 255.0));
                on = max(on, AnySel(tex2D(_MainTex, i.uv + float2(-tx1.x, 0)).r * 255.0));
                on = max(on, AnySel(tex2D(_MainTex, i.uv + float2(0,  tx1.y)).r * 255.0));
                on = max(on, AnySel(tex2D(_MainTex, i.uv + float2(0, -tx1.y)).r * 255.0));

                // 抗锯齿：按「一个像素跨越多少 texel」自适应，缩小时线也不会断开
                float aa = max(0.75, fwidth(dist) * 0.55);
                float a = on * (1.0 - smoothstep(lim - aa, lim, dist)) * _Color.a;
                return fixed4(_Color.rgb, a);
            }
            ENDCG
        }
    }
    Fallback Off
}
