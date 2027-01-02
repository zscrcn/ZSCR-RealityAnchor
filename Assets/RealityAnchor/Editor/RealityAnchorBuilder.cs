using System.IO;
using System.Collections.Generic;
using TMPro;
using UdonSharp;
using UdonSharpEditor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditorInternal;
using UnityEngine;
using VRC.SDK3.Components;
using VRC.SDKBase;
using VRC.Udon;

// 在博物馆场景里一键生成「现实锚点」面板
public class RealityAnchorBuilder
{
    private const string ScenePath = "Assets/Scenes/VRCDefaultWorldScene.unity";
    private const string FontPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/SIMKAI SDF.asset";
    private const string MatDir = "Assets/RealityAnchor/Materials";
    private const string RootName = "[现实锚点]";
    private const float K = 400f; // 每米 400 个 TMP 单位

    // 离线城市表：名称 / 纬度 / 经度
    public static readonly string[] Cities = new string[]
    {
        "白银", "兰州", "庆阳", "天水", "平凉", "定西", "武威", "张掖", "酒泉", "嘉峪关",
        "敦煌", "银川", "西安", "咸阳", "宝鸡", "汉中", "榆林", "西宁", "乌鲁木齐", "成都",
        "重庆", "北京", "天津", "上海", "南京", "杭州", "苏州", "无锡", "绍兴", "武汉",
        "长沙", "广州", "深圳", "厦门", "郑州", "济南", "青岛", "沈阳", "大连", "哈尔滨",
        "长春", "昆明", "贵阳", "南宁", "海口", "拉萨", "呼和浩特", "太原", "石家庄", "合肥",
        "福州", "南昌", "唐山", "秦皇岛", "邯郸", "邢台", "保定", "张家口", "承德", "沧州",
        "廊坊", "衡水", "大同", "阳泉", "长治", "晋城", "朔州", "晋中", "运城", "忻州",
        "临汾", "吕梁", "包头", "乌海", "赤峰", "通辽", "鄂尔多斯", "呼伦贝尔", "巴彦淖尔", "乌兰察布",
        "鞍山", "抚顺", "本溪", "丹东", "锦州", "营口", "阜新", "辽阳", "盘锦", "铁岭",
        "朝阳", "葫芦岛", "吉林", "四平", "通化", "白山", "松原", "白城", "延边", "齐齐哈尔",
        "鸡西", "鹤岗", "双鸭山", "大庆", "伊春", "佳木斯", "牡丹江", "黑河", "绥化", "徐州",
        "常州", "南通", "连云港", "淮安", "盐城", "扬州", "镇江", "泰州", "宿迁", "宁波",
        "温州", "嘉兴", "湖州", "金华", "衢州", "舟山", "台州", "丽水", "芜湖", "蚌埠",
        "淮南", "马鞍山", "淮北", "铜陵", "安庆", "黄山", "滁州", "阜阳", "宿州", "六安",
        "亳州", "池州", "宣城", "莆田", "三明", "泉州", "漳州", "南平", "龙岩", "宁德",
        "景德镇", "九江", "新余", "鹰潭", "赣州", "吉安", "宜春", "抚州", "上饶", "淄博",
        "枣庄", "东营", "烟台", "潍坊", "济宁", "泰安", "威海", "日照", "临沂", "德州",
        "聊城", "滨州", "菏泽", "开封", "洛阳", "平顶山", "安阳", "鹤壁", "新乡", "焦作",
        "濮阳", "许昌", "漯河", "三门峡", "南阳", "商丘", "信阳", "周口", "驻马店", "黄石",
        "十堰", "宜昌", "襄阳", "鄂州", "荆门", "孝感", "荆州", "黄冈", "咸宁", "随州",
        "株洲", "湘潭", "衡阳", "邵阳", "岳阳", "常德", "张家界", "益阳", "郴州", "永州",
        "怀化", "娄底", "珠海", "汕头", "佛山", "韶关", "湛江", "肇庆", "江门", "茂名",
        "惠州", "梅州", "汕尾", "河源", "阳江", "清远", "东莞", "中山", "潮州", "揭阳",
        "云浮", "柳州", "桂林", "梧州", "北海", "防城港", "钦州", "贵港", "玉林", "百色",
        "贺州", "河池", "来宾", "崇左", "三亚", "自贡", "攀枝花", "泸州", "德阳", "绵阳",
        "广元", "遂宁", "内江", "乐山", "南充", "眉山", "宜宾", "广安", "达州", "雅安",
        "巴中", "资阳", "六盘水", "遵义", "安顺", "毕节", "铜仁", "曲靖", "玉溪", "保山",
        "昭通", "丽江", "普洱", "临沧", "大理", "日喀则", "昌都", "林芝", "山南", "那曲",
        "渭南", "延安", "安康", "商洛", "陇南", "海东", "石嘴山", "吴忠", "固原", "中卫",
        "克拉玛依", "吐鲁番", "哈密",
        "兴安", "锡林郭勒", "阿拉善", "辽源", "七台河", "大兴安岭", "萍乡", "恩施", "湘西", "三沙",
        "儋州", "阿坝", "甘孜", "凉山", "黔西南", "黔东南", "黔南", "楚雄", "红河", "文山",
        "西双版纳", "德宏", "怒江", "迪庆", "阿里", "铜川", "金昌", "临夏", "甘南", "海北",
        "黄南", "海南", "果洛", "玉树", "海西", "昌吉", "博尔塔拉", "巴音郭楞", "克孜勒苏", "伊犁",
        "阿克苏", "喀什", "和田", "塔城", "阿勒泰",
    };

    public static readonly float[] Lats = new float[]
    {
        36.5583f, 36.0611f, 35.7386f, 34.5809f, 35.5428f, 35.5796f, 37.9283f, 38.9257f, 39.7325f, 39.7729f,
        40.1421f, 38.4872f, 34.3416f, 34.3330f, 34.3614f, 33.0677f, 38.2853f, 36.6171f, 43.8256f, 30.5728f,
        29.5630f, 39.9042f, 39.0842f, 31.2304f, 32.0603f, 30.2741f, 31.2989f, 31.4912f, 30.0023f, 30.5928f,
        28.2282f, 23.1291f, 22.5431f, 24.4798f, 34.7466f, 36.6512f, 36.0671f, 41.8057f, 38.9140f, 45.8038f,
        43.8171f, 25.0389f, 26.6470f, 22.8170f, 20.0440f, 29.6520f, 40.8424f, 37.8706f, 38.0428f, 31.8206f,
        26.0745f, 28.6820f, 39.6305f, 39.9354f, 36.6255f, 37.0708f, 38.8739f, 40.7686f, 40.9515f, 38.3037f,
        39.5378f, 37.7389f, 40.0768f, 37.8569f, 36.1954f, 35.4907f, 39.3317f, 37.6870f, 35.0263f, 38.4167f,
        36.0880f, 37.5194f, 40.6574f, 39.7437f, 42.2586f, 43.6174f, 39.6086f, 49.2116f, 40.7574f, 40.9945f,
        41.1086f, 41.8807f, 41.2943f, 40.1290f, 41.0951f, 40.6674f, 42.0217f, 41.2733f, 41.1245f, 42.2862f,
        41.5737f, 40.7110f, 43.8379f, 43.1704f, 41.7284f, 41.9400f, 45.1412f, 45.6196f, 42.9048f, 47.3543f,
        45.2952f, 47.3498f, 46.6762f, 46.5891f, 47.7276f, 46.7998f, 44.5514f, 50.2452f, 46.6538f, 34.2058f,
        31.8107f, 31.9802f, 34.5967f, 33.6103f, 33.3495f, 32.3944f, 32.1874f, 32.4560f, 33.9630f, 29.8683f,
        27.9938f, 30.7522f, 30.8703f, 29.0784f, 28.9417f, 29.9853f, 28.6564f, 28.4515f, 31.3525f, 32.9155f,
        32.6254f, 31.6704f, 33.9552f, 30.9454f, 30.5433f, 29.7148f, 32.3016f, 32.8900f, 33.6463f, 31.7350f,
        33.8446f, 30.6648f, 30.9457f, 25.4541f, 26.2639f, 24.8741f, 24.5131f, 26.6417f, 25.0751f, 26.6656f,
        29.2687f, 29.7051f, 27.8175f, 28.2601f, 25.8309f, 27.1139f, 27.8143f, 27.9492f, 28.4550f, 36.8131f,
        34.8109f, 37.4346f, 37.4638f, 36.7069f, 35.4149f, 36.1996f, 37.5128f, 35.4164f, 35.1042f, 37.4340f,
        36.4568f, 37.3835f, 35.2333f, 34.7971f, 34.6197f, 33.7662f, 36.1034f, 35.7472f, 35.3030f, 35.2159f,
        35.7615f, 34.0357f, 33.5815f, 34.7730f, 32.9908f, 34.4144f, 32.1470f, 33.6253f, 33.0117f, 30.1998f,
        32.6290f, 30.6919f, 32.0090f, 30.3907f, 31.0354f, 30.9246f, 30.3351f, 30.4537f, 29.8414f, 31.6905f,
        27.8274f, 27.8297f, 26.8938f, 27.2389f, 29.3571f, 29.0316f, 29.1274f, 28.5539f, 25.7704f, 26.4205f,
        27.5540f, 27.7003f, 22.2707f, 23.3541f, 23.0215f, 24.8101f, 21.2707f, 23.0470f, 22.5789f, 21.6629f,
        23.1114f, 24.2886f, 22.7862f, 23.7438f, 21.8594f, 23.6817f, 23.0207f, 22.5176f, 23.6567f, 23.5498f,
        22.9152f, 24.3146f, 25.2736f, 23.4769f, 21.4813f, 21.6866f, 21.9809f, 23.1115f, 22.6314f, 23.9022f,
        24.4035f, 24.6929f, 23.7520f, 22.3772f, 18.2528f, 29.3392f, 26.5823f, 28.8717f, 31.1270f, 31.4675f,
        32.4357f, 30.5328f, 29.5802f, 29.5521f, 30.8373f, 30.0754f, 28.7602f, 30.4560f, 31.2093f, 29.9805f,
        31.8671f, 30.1289f, 26.5846f, 27.7256f, 26.2455f, 27.3017f, 27.7183f, 25.4900f, 24.3505f, 25.1120f,
        27.3380f, 26.8721f, 22.7773f, 23.8863f, 25.6065f, 29.2676f, 31.1406f, 29.6489f, 29.2379f, 31.4762f,
        34.4994f, 36.5853f, 32.6849f, 33.8683f, 33.4007f, 36.5029f, 38.9841f, 37.9976f, 36.0158f, 37.5148f,
        45.5806f, 42.9513f, 42.8270f,
        46.0760f, 43.9330f, 38.8510f, 42.8880f, 45.7710f, 52.9720f, 27.6220f, 30.2720f, 28.3140f, 16.9350f,
        19.5210f, 31.8990f, 30.0500f, 27.8940f, 25.0880f, 26.5830f, 26.2590f, 25.0330f, 23.3660f, 23.3690f,
        22.0090f, 24.4330f, 25.8220f, 27.8190f, 32.5030f, 34.8970f, 38.5210f, 35.6010f, 35.0000f, 36.9540f,
        35.5160f, 36.2860f, 34.4740f, 33.0050f, 37.3690f, 44.0110f, 44.9060f, 41.7260f, 39.7160f, 43.9090f,
        41.1680f, 39.4700f, 37.1140f, 46.7460f, 47.8450f,
    };

    public static readonly float[] Lons = new float[]
    {
        104.1708f, 103.8343f, 107.6386f, 105.7249f, 106.6811f, 104.6262f, 102.6380f, 100.4498f, 98.4941f, 98.2891f,
        94.6618f, 106.2309f, 108.9398f, 108.7091f, 107.2373f, 107.0237f, 109.7345f, 101.7782f, 87.6168f, 104.0668f,
        106.5516f, 116.4074f, 117.2009f, 121.4737f, 118.7969f, 120.1551f, 120.5853f, 120.3119f, 120.5810f, 114.3055f,
        112.9388f, 113.2644f, 114.0579f, 118.0894f, 113.6254f, 117.1201f, 120.3826f, 123.4315f, 121.6147f, 126.5350f,
        125.3235f, 102.7183f, 106.6302f, 108.3665f, 110.1999f, 91.1721f, 111.7490f, 112.5489f, 114.5149f, 117.2272f,
        119.2965f, 115.8579f, 118.1804f, 119.6005f, 114.5391f, 114.5048f, 115.4646f, 114.8869f, 117.9634f, 116.8388f,
        116.6835f, 115.6706f, 113.3001f, 113.5804f, 113.1163f, 112.8513f, 112.4328f, 112.7528f, 111.0039f, 112.7341f,
        111.5190f, 111.1444f, 109.8403f, 106.7933f, 118.8870f, 122.2434f, 109.7811f, 119.7658f, 107.3877f, 113.1329f,
        122.9946f, 123.9573f, 123.7665f, 124.3547f, 121.1270f, 122.2351f, 121.6704f, 123.2369f, 122.0707f, 123.8420f,
        120.4512f, 120.8369f, 126.5494f, 124.3506f, 125.9399f, 126.4236f, 124.8252f, 122.8390f, 129.5086f, 123.9182f,
        130.9694f, 130.2977f, 131.1570f, 125.1036f, 128.8410f, 130.3189f, 129.6331f, 127.5288f, 126.9686f, 117.2841f,
        119.9737f, 120.8943f, 119.2216f, 119.0153f, 120.1614f, 119.4124f, 119.4250f, 119.9229f, 118.2754f, 121.5440f,
        120.6994f, 120.7500f, 120.0933f, 119.6474f, 118.8742f, 122.2072f, 121.4208f, 119.9219f, 118.4331f, 117.3892f,
        116.9998f, 118.5061f, 116.7987f, 117.8119f, 117.0635f, 118.3376f, 118.3171f, 115.8142f, 116.9640f, 116.5220f,
        115.7787f, 117.4917f, 118.7591f, 119.0077f, 117.6387f, 118.6757f, 117.6471f, 118.1787f, 117.0173f, 119.5482f,
        117.1784f, 116.0019f, 114.9172f, 117.0697f, 114.9354f, 114.9930f, 114.4162f, 116.3580f, 117.9430f, 118.0548f,
        117.5572f, 118.6747f, 121.4479f, 119.1618f, 116.5871f, 117.0878f, 122.1204f, 119.5268f, 118.3564f, 116.3594f,
        115.9855f, 117.9707f, 115.4696f, 114.3073f, 112.4540f, 113.1926f, 114.3931f, 114.2952f, 113.9268f, 113.2418f,
        115.0293f, 113.8523f, 114.0168f, 111.2003f, 112.5283f, 115.6563f, 114.0913f, 114.6969f, 114.0227f, 115.0391f,
        110.7980f, 111.2865f, 112.1224f, 114.8948f, 112.1990f, 113.9163f, 112.2419f, 114.8725f, 114.3225f, 113.3826f,
        113.1340f, 112.9441f, 112.5719f, 111.4677f, 113.1289f, 111.6988f, 110.4794f, 112.3552f, 113.0146f, 111.6134f,
        109.9988f, 111.9963f, 113.5767f, 116.6819f, 113.1214f, 113.5972f, 110.3594f, 112.4659f, 113.0819f, 110.9255f,
        114.4158f, 116.1226f, 115.3753f, 114.7004f, 111.9624f, 113.0563f, 113.7518f, 113.3927f, 116.6323f, 116.3729f,
        112.0443f, 109.4281f, 110.2900f, 111.2793f, 109.1200f, 108.3547f, 108.6249f, 109.5984f, 110.1812f, 106.6165f,
        111.5668f, 108.0854f, 109.2211f, 107.3646f, 109.5119f, 104.7784f, 101.7186f, 105.4434f, 104.3980f, 104.6796f,
        105.8436f, 105.5929f, 105.0584f, 103.7659f, 106.1107f, 103.8485f, 104.6432f, 106.6333f, 107.4680f, 103.0011f,
        106.7473f, 104.6277f, 104.8309f, 106.9272f, 105.9322f, 105.2916f, 109.1915f, 103.7962f, 102.5439f, 99.1611f,
        103.7172f, 100.2299f, 100.9657f, 100.0870f, 100.2676f, 88.8830f, 97.1720f, 94.3615f, 91.7735f, 92.0517f,
        109.5029f, 109.4900f, 109.0293f, 109.9404f, 104.9262f, 102.1042f, 106.3845f, 106.1988f, 106.2426f, 105.1896f,
        84.8892f, 89.1895f, 93.5150f,
        122.0700f, 116.0860f, 105.7280f, 125.1430f, 131.0030f, 122.5290f, 113.8550f, 109.4880f, 109.7390f, 112.3390f,
        109.5810f, 102.2210f, 101.9600f, 102.2640f, 104.8950f, 107.9820f, 107.5180f, 101.5460f, 103.3840f, 104.2440f,
        100.7970f, 98.5850f, 98.8560f, 99.7060f, 80.1050f, 108.9450f, 102.1880f, 103.2100f, 102.9110f, 100.9000f,
        102.0150f, 100.6200f, 100.2450f, 97.0060f, 97.3700f, 87.3080f, 82.0750f, 86.1740f, 76.1680f, 81.2770f,
        80.2600f, 75.9900f, 79.9220f, 82.9800f, 88.1410f,
    };

    // 四个直辖市的区县表（截至 2026-08-31 的县以上行政区划，和纯真库 gb2260-2026 对齐）。
    // 直辖市没有"地级市"这一层，IP 库若能给到区县（纯真库常带，如 "中国–重庆–重庆–渝中区 电信"），
    // 面板就显示成「重庆 渝中区 · 名字」；给不到区县就只显示「重庆」，不瞎猜。
    // 每条写法：全名|别名1/别名2（别名只在该市全名都没命中时才用，用来兼容旧称和简称）。
    // 注意：2025-11 重庆撤销江北区、渝北区，设立两江新区（原江北区+原渝北区大部+北碚区5街镇），
    // 所以区县表里是 25 区+8 县+4 自治县=37 个，旧称江北区/渝北区/北部新区统一归到两江新区。
    private static readonly string[] MuniRowsBeijing = new string[]
    {
        "东城区|东城", "西城区|西城", "朝阳区|朝阳", "丰台区|丰台", "石景山区|石景山", "海淀区|海淀",
        "门头沟区|门头沟", "房山区|房山", "通州区|通州", "顺义区|顺义", "昌平区|昌平", "大兴区|大兴",
        "怀柔区|怀柔", "平谷区|平谷", "密云区|密云", "延庆区|延庆",
    };

    private static readonly string[] MuniRowsTianjin = new string[]
    {
        "和平区|和平", "河东区|河东", "河西区|河西", "南开区|南开", "河北区|河北", "红桥区|红桥",
        "东丽区|东丽", "西青区|西青", "津南区|津南", "北辰区|北辰", "武清区|武清", "宝坻区|宝坻",
        "滨海新区|滨海", "宁河区|宁河", "静海区|静海", "蓟州区|蓟州",
    };

    private static readonly string[] MuniRowsShanghai = new string[]
    {
        "黄浦区|黄浦", "徐汇区|徐汇", "长宁区|长宁", "静安区|静安", "普陀区|普陀", "虹口区|虹口",
        "杨浦区|杨浦", "闵行区|闵行", "宝山区|宝山", "嘉定区|嘉定", "浦东新区|浦东", "金山区|金山",
        "松江区|松江", "青浦区|青浦", "奉贤区|奉贤", "崇明区|崇明",
    };

    private static readonly string[] MuniRowsChongqing = new string[]
    {
        "万州区|万州", "涪陵区|涪陵", "渝中区|渝中", "大渡口区|大渡口", "沙坪坝区|沙坪坝", "九龙坡区|九龙坡",
        "南岸区|南岸", "北碚区|北碚", "綦江区|綦江/綦江县/万盛", "大足区|大足/大足县/双桥", "巴南区|巴南",
        "黔江区|黔江", "长寿区|长寿/长寿县", "江津区|江津/江津市", "合川区|合川/合川市", "永川区|永川/永川市",
        "南川区|南川/南川市", "璧山区|璧山/璧山县", "铜梁区|铜梁/铜梁县", "潼南区|潼南/潼南县",
        "荣昌区|荣昌/荣昌县", "开州区|开州/开县", "梁平区|梁平/梁平县", "武隆区|武隆/武隆县",
        "两江新区|两江/江北区/渝北区/北部新区", "城口县|城口", "丰都县|丰都", "垫江县|垫江", "忠县|忠县",
        "云阳县|云阳", "奉节县|奉节", "巫山县|巫山", "巫溪县|巫溪", "石柱土家族自治县|石柱/石柱县",
        "秀山土家族苗族自治县|秀山/秀山县", "酉阳土家族苗族自治县|酉阳/酉阳县", "彭水苗族土家族自治县|彭水/彭水县",
    };

    // 兰州、白银的区县表（同源 2026-08-31 区划代码：兰州 5 区 3 县、白银 2 区 3 县）。
    // 纯真库对甘肃电信分地市的分段常带区县（如 "中国–甘肃–兰州–城关区 电信"、"中国–甘肃–白银–靖远县 电信"），
    // 命中就显示「甘肃 兰州 城关区 · 名字」/「甘肃 白银 靖远县 · 名字」；没写区县就只到市。
    // 注意：白银区不设"白银"这种别名，否则 "中国–甘肃–白银 电信" 会被误当成白银区。
    private static readonly string[] MuniRowsLanzhou = new string[]
    {
        "城关区|城关", "七里河区|七里河", "西固区|西固", "安宁区|安宁",
        "红古区|红古", "永登县|永登", "皋兰县|皋兰", "榆中县|榆中",
    };

    private static readonly string[] MuniRowsBaiyin = new string[]
    {
        "白银区", "平川区|平川", "靖远县|靖远", "会宁县|会宁", "景泰县|景泰",
    };

    // 把区县表摊平：名字 / 所属城市（Cities 下标）/ 别名文本 / 别名对应的区县下标
    public static void GetDistrictTables(out string[] names, out int[] cityIdx, out string[] aliasText, out int[] aliasIdx)
    {
        var ns = new List<string>();
        var cs = new List<int>();
        var at = new List<string>();
        var ai = new List<int>();
        string[][] groups = { MuniRowsBeijing, MuniRowsTianjin, MuniRowsShanghai, MuniRowsChongqing, MuniRowsLanzhou, MuniRowsBaiyin };
        string[] muni = { "北京", "天津", "上海", "重庆", "兰州", "白银" };
        for (int g = 0; g < muni.Length; g++)
        {
            int ci = System.Array.IndexOf(Cities, muni[g]);
            if (ci < 0) { Debug.LogError("[RA] 区县表找不到直辖市 " + muni[g]); continue; }
            foreach (string row in groups[g])
            {
                string[] parts = row.Split('|');
                string nm = parts[0];
                int di = ns.Count;
                ns.Add(nm);
                cs.Add(ci);
                if (parts.Length > 1 && parts[1].Length > 0)
                {
                    foreach (string al in parts[1].Split('/'))
                    {
                        if (al.Length == 0) continue;
                        at.Add(al);
                        ai.Add(di);
                    }
                }
            }
        }
        names = ns.ToArray();
        cityIdx = cs.ToArray();
        aliasText = at.ToArray();
        aliasIdx = ai.ToArray();
    }

    // IP 库返回的 region / city 是英文拼音（ipwho.is 给的是 "Gansu Sheng" / "Lanzhou"），
    // 字符串比坐标准得多：坐标常常直接给成省会坐标，城市字段才反映出口真实落在哪。
    // 匹配用"包含 + 取最长"，所以 shaanxi 不会被 shanxi 抢走、xianyang 不会被 xian 抢走。
    public static readonly string[] CityKeys = new string[]
    {
        "baiyin", "lanzhou", "qingyang", "tianshui", "pingliang", "dingxi", "wuwei", "zhangye", "jiuquan", "jiayuguan",
        "dunhuang", "yinchuan", "xian", "xianyang", "baoji", "hanzhong", "yulin", "xining", "urumqi", "chengdu",
        "chongqing", "beijing", "tianjin", "shanghai", "nanjing", "hangzhou", "suzhou", "wuxi", "shaoxing", "wuhan",
        "changsha", "guangzhou", "shenzhen", "xiamen", "zhengzhou", "jinan", "qingdao", "shenyang", "dalian", "harbin",
        "changchun", "kunming", "guiyang", "nanning", "haikou", "lhasa", "hohhot", "taiyuan", "shijiazhuang", "hefei",
        "fuzhou", "nanchang", "tangshan", "qinhuangdao", "handan", "xingtai", "baoding", "zhangjiakou", "chengde", "cangzhou",
        "langfang", "hengshui", "datong", "yangquan", "changzhi", "jincheng", "shuozhou", "jinzhong", "yuncheng", "xinzhou",
        "linfen", "lvliang", "baotou", "wuhai", "chifeng", "tongliao", "ordos", "hulunbuir", "bayannur", "ulangab",
        "anshan", "fushun", "benxi", "dandong", "jinzhou", "yingkou", "fuxin", "liaoyang", "panjin", "tieling",
        "chaoyang", "huludao", "jilin", "siping", "tonghua", "baishan", "songyuan", "baicheng", "yanbian", "qiqihar",
        "jixi", "hegang", "shuangyashan", "daqing", "yichunhl", "jiamusi", "mudanjiang", "heihe", "suihua", "xuzhou",
        "changzhou", "nantong", "lianyungang", "huaian", "yancheng", "yangzhou", "zhenjiang", "tzjiangsu", "suqian", "ningbo",
        "wenzhou", "jiaxing", "huzhou", "jinhua", "quzhou", "zhoushan", "taizhou", "lishui", "wuhu", "bengbu",
        "huainan", "maanshan", "huaibei", "tongling", "anqing", "huangshan", "chuzhou", "fuyang", "szanhui", "luan",
        "bozhou", "chizhou", "xuancheng", "putian", "sanming", "quanzhou", "zhangzhou", "nanping", "longyan", "ningde",
        "jingdezhen", "jiujiang", "xinyu", "yingtan", "ganzhou", "jian", "yichun", "fuzhoujx", "shangrao", "zibo",
        "zaozhuang", "dongying", "yantai", "weifang", "jining", "taian", "weihai", "rizhao", "linyi", "dezhou",
        "liaocheng", "binzhou", "heze", "kaifeng", "luoyang", "pingdingshan", "anyang", "hebi", "xinxiang", "jiaozuo",
        "puyang", "xuchang", "luohe", "sanmenxia", "nanyang", "shangqiu", "xinyang", "zhoukou", "zhumadian", "huangshi",
        "shiyan", "yichang", "xiangyang", "ezhou", "jingmen", "xiaogan", "jingzhou", "huanggang", "xianning", "suizhou",
        "zhuzhou", "xiangtan", "hengyang", "shaoyang", "yueyang", "changde", "zhangjiajie", "yiyang", "chenzhou", "yongzhou",
        "huaihua", "loudi", "zhuhai", "shantou", "foshan", "shaoguan", "zhanjiang", "zhaoqing", "jiangmen", "maoming",
        "huizhou", "meizhou", "shanwei", "heyuan", "yangjiang", "qingyuan", "dongguan", "zhongshan", "chaozhou", "jieyang",
        "yunfu", "liuzhou", "guilin", "wuzhou", "beihai", "fangchenggang", "qinzhou", "guigang", "yulingx", "baise",
        "hezhou", "hechi", "laibin", "chongzuo", "sanya", "zigong", "panzhihua", "luzhou", "deyang", "mianyang",
        "guangyuan", "suining", "neijiang", "leshan", "nanchong", "meishan", "yibin", "guangan", "dazhou", "yaan",
        "bazhong", "ziyang", "liupanshui", "zunyi", "anshun", "bijie", "tongren", "qujing", "yuxi", "baoshan",
        "zhaotong", "lijiang", "puer", "lincang", "dali", "shigatse", "chamdo", "nyingchi", "shannan", "nagqu",
        "weinan", "yanan", "ankang", "shangluo", "longnan", "haidong", "shizuishan", "wuzhong", "guyuan", "zhongwei",
        "karamay", "turpan", "hami",
        "xingan", "xilinguole", "alashan", "liaoyuan", "qitaihe", "daxinganling", "pingxiang", "enshi", "xiangxi", "sansha",
        "danzhou", "aba", "ganzi", "liangshan", "qianxinan", "qiandongnan", "qiannan", "chuxiong", "honghe", "wenshan",
        "xishuangbanna", "dehong", "nujiang", "diqing", "ali", "tongchuan", "jinchang", "linxia", "gannan", "haibei",
        "huangnan", "hainan", "guoluo", "yushu", "haixi", "changji", "bortala", "bayinguoleng", "kezilesu", "yili",
        "akesu", "kashi", "hetian", "tacheng", "aletai",
    };

    public static readonly string[] CityKeys2 = new string[]
    {
        "", "", "", "", "", "", "", "", "", "",
        "", "", "", "", "", "", "", "", "wulumuqi", "",
        "", "", "", "", "", "", "", "", "", "",
        "", "", "", "", "", "", "", "", "", "haerbin",
        "", "", "", "", "", "lasa", "huhehaote", "", "", "",
        "", "", "", "", "", "", "", "", "", "",
        "", "", "", "", "", "", "", "", "", "",
        "", "", "", "", "", "", "eerduosi", "", "", "ulanqab",
        "", "", "", "", "", "", "", "", "", "",
        "", "", "", "", "", "", "", "", "yanji", "",
        "", "", "", "", "", "", "", "", "", "",
        "", "", "", "", "", "", "", "", "", "",
        "", "", "", "", "", "", "", "", "", "",
        "", "", "", "", "", "", "", "", "", "",
        "", "", "", "", "", "", "", "", "", "",
        "", "", "", "", "", "", "", "", "", "",
        "", "", "", "", "", "", "", "", "", "",
        "", "", "", "", "", "", "", "", "", "",
        "", "", "", "", "", "", "", "", "", "",
        "", "", "", "", "", "", "", "", "", "",
        "", "", "", "", "", "", "", "", "", "",
        "", "", "", "", "", "", "", "", "", "",
        "", "", "", "", "", "", "", "", "", "",
        "", "", "", "", "", "", "", "", "", "",
        "", "", "", "", "", "", "", "", "", "",
        "", "", "", "", "", "", "", "", "", "",
        "", "", "", "", "", "", "", "", "", "",
        "", "", "", "", "", "rikaze", "", "", "", "",
        "", "", "", "", "", "", "", "", "", "",
        "kelamayi", "", "",
        "", "xilingol", "alxa", "", "", "", "", "", "", "",
        "", "", "", "", "", "", "", "", "", "",
        "", "", "", "", "ngari", "", "", "", "", "",
        "", "", "", "", "", "", "boertala", "bayingolin", "kizilsu", "ili",
        "aksu", "kashgar", "hotan", "", "altay",
    };

    // 省关键词，顺序与 prov_anchors.txt 完全一致（0 北京 … 27 甘肃 … 33 澳门）
    public static readonly string[] ProvKeys = new string[]
    {
        "beijing", "tianjin", "hebei", "shanxi", "neimenggu", "liaoning", "jilin", "heilongjiang",
        "shanghai", "jiangsu", "zhejiang", "anhui", "fujian", "jiangxi", "shandong", "henan",
        "hubei", "hunan", "guangdong", "guangxi", "hainan", "chongqing", "sichuan", "guizhou",
        "yunnan", "xizang", "shaanxi", "gansu", "qinghai", "ningxia", "xinjiang", "taiwan",
        "hong kong", "macao"
    };

    public static readonly string[] ProvKeys2 = new string[]
    {
        "", "", "", "", "inner mongolia", "", "", "",
        "", "", "", "", "", "", "", "",
        "", "", "", "", "", "", "", "",
        "", "tibet", "", "", "", "", "", "",
        "hongkong", "macau"
    };

    // 每座城市期望落在哪个省（省表顺序 0 北京 … 27 甘肃 … 33 澳门），只用于编辑器自检
    public static readonly int[] CityProvExpect = new int[]
    {
        27, 27, 27, 27, 27, 27, 27, 27, 27, 27, 27, 29, 26, 26, 26, 26, 26, 28, 30, 22,
        21, 0, 1, 8, 9, 10, 9, 9, 10, 16, 17, 18, 18, 12, 15, 14, 14, 5, 5, 7,
        6, 24, 23, 19, 20, 25, 4, 3, 2, 11, 12, 13, 2, 2, 2, 2, 2, 2, 2, 2,
        2, 2, 3, 3, 3, 3, 3, 3, 3, 3, 3, 3, 4, 4, 4, 4, 4, 4, 4, 4,
        5, 5, 5, 5, 5, 5, 5, 5, 5, 5, 5, 5, 6, 6, 6, 6, 6, 6, 6, 7,
        7, 7, 7, 7, 7, 7, 7, 7, 7, 9, 9, 9, 9, 9, 9, 9, 9, 9, 9, 10,
        10, 10, 10, 10, 10, 10, 10, 10, 11, 11, 11, 11, 11, 11, 11, 11, 11, 11, 11, 11,
        11, 11, 11, 12, 12, 12, 12, 12, 12, 12, 13, 13, 13, 13, 13, 13, 13, 13, 13, 14,
        14, 14, 14, 14, 14, 14, 14, 14, 14, 14, 14, 14, 14, 15, 15, 15, 15, 15, 15, 15,
        15, 15, 15, 15, 15, 15, 15, 15, 15, 16, 16, 16, 16, 16, 16, 16, 16, 16, 16, 16,
        17, 17, 17, 17, 17, 17, 17, 17, 17, 17, 17, 17, 18, 18, 18, 18, 18, 18, 18, 18,
        18, 18, 18, 18, 18, 18, 18, 18, 18, 18, 18, 19, 19, 19, 19, 19, 19, 19, 19, 19,
        19, 19, 19, 19, 20, 22, 22, 22, 22, 22, 22, 22, 22, 22, 22, 22, 22, 22, 22, 22,
        22, 22, 23, 23, 23, 23, 23, 24, 24, 24, 24, 24, 24, 24, 24, 25, 25, 25, 25, 25,
        26, 26, 26, 26, 27, 28, 29, 29, 29, 29, 30, 30, 30,
        4, 4, 4, 6, 7, 7, 13, 16, 17, 20,
        20, 22, 22, 22, 23, 23, 23, 24, 24, 24,
        24, 24, 24, 24, 25, 26, 27, 27, 27, 28,
        28, 28, 28, 28, 28, 30, 30, 30, 30, 30,
        30, 30, 30, 30, 30,
    };

    // 境外国家/地区表：国家码 / 中文名 / 在国家标准世界地图上的归一化位置（从左到右 0→1，从上到下 0→1）
    // 前 28 项为手工量取的常用访客来源；后 92 项由 Natural Earth 1:110m 国家/地区标签点经本图投影标定换算，只要求落进对应国家/地区版图。
    public static readonly string[] WorldCodes = new string[]
    {
        "JP", "KR", "KP", "SG", "US", "CA", "AU", "GB", "DE", "FR",
        "RU", "IN", "BR", "AR", "ZA", "EG", "TH", "VN", "MY", "PH",
        "ID", "NZ", "MX", "AE", "SA", "TR", "KZ", "MN", "IT", "ES",
        "PT", "NL", "BE", "CH", "AT", "SE", "NO", "DK", "FI", "IE",
        "PL", "CZ", "HU", "RO", "GR", "UA", "BY", "RS", "HR", "SK",
        "BG", "LT", "LV", "EE", "IS", "IR", "IQ", "IL", "JO", "LB",
        "KW", "QA", "OM", "BH", "YE", "SY", "GE", "AM", "AZ", "UZ",
        "TM", "KG", "TJ", "PK", "BD", "LK", "NP", "AF", "MM", "KH",
        "LA", "BN", "MA", "DZ", "TN", "LY", "SD", "ET", "KE", "TZ",
        "UG", "GH", "NG", "SN", "CI", "CM", "AO", "MZ", "ZW", "NA",
        "BW", "MG", "CD", "ZM", "GT", "CR", "PA", "CU", "DO", "JM",
        "CL", "CO", "PE", "VE", "EC", "BO", "PY", "UY", "PG", "FJ"
    };
    public static readonly string[] WorldNames = new string[]
    {
        "日本", "韩国", "朝鲜", "新加坡", "美国", "加拿大", "澳大利亚", "英国", "德国", "法国",
        "俄罗斯", "印度", "巴西", "阿根廷", "南非", "埃及", "泰国", "越南", "马来西亚", "菲律宾",
        "印度尼西亚", "新西兰", "墨西哥", "阿联酋", "沙特阿拉伯", "土耳其", "哈萨克斯坦", "蒙古", "意大利", "西班牙",
        "葡萄牙", "荷兰", "比利时", "瑞士", "奥地利", "瑞典", "挪威", "丹麦", "芬兰", "爱尔兰",
        "波兰", "捷克", "匈牙利", "罗马尼亚", "希腊", "乌克兰", "白俄罗斯", "塞尔维亚", "克罗地亚", "斯洛伐克",
        "保加利亚", "立陶宛", "拉脱维亚", "爱沙尼亚", "冰岛", "伊朗", "伊拉克", "以色列", "约旦", "黎巴嫩",
        "科威特", "卡塔尔", "阿曼", "巴林", "也门", "叙利亚", "格鲁吉亚", "亚美尼亚", "阿塞拜疆", "乌兹别克斯坦",
        "土库曼斯坦", "吉尔吉斯斯坦", "塔吉克斯坦", "巴基斯坦", "孟加拉国", "斯里兰卡", "尼泊尔", "阿富汗", "缅甸", "柬埔寨",
        "老挝", "文莱", "摩洛哥", "阿尔及利亚", "突尼斯", "利比亚", "苏丹", "埃塞俄比亚", "肯尼亚", "坦桑尼亚",
        "乌干达", "加纳", "尼日利亚", "塞内加尔", "科特迪瓦", "喀麦隆", "安哥拉", "莫桑比克", "津巴布韦", "纳米比亚",
        "博茨瓦纳", "马达加斯加", "刚果民主共和国", "赞比亚", "危地马拉", "哥斯达黎加", "巴拿马", "古巴", "多米尼加", "牙买加",
        "智利", "哥伦比亚", "秘鲁", "委内瑞拉", "厄瓜多尔", "玻利维亚", "巴拉圭", "乌拉圭", "巴布亚新几内亚", "斐济"
    };
    public static readonly float[] WorldU = new float[]
    {
        0.473f, 0.442f, 0.441f, 0.365f, 0.795f, 0.770f, 0.478f, 0.163f, 0.191f, 0.163f,
        0.335f, 0.300f, 0.920f, 0.865f, 0.188f, 0.196f, 0.360f, 0.377f, 0.363f, 0.418f,
        0.410f, 0.565f, 0.805f, 0.240f, 0.233f, 0.215f, 0.317f, 0.395f, 0.172f, 0.130f,
        0.119f, 0.179f, 0.173f, 0.169f, 0.185f, 0.242f, 0.211f, 0.195f, 0.250f, 0.154f,
        0.206f, 0.193f, 0.195f, 0.204f, 0.185f, 0.228f, 0.229f, 0.192f, 0.186f, 0.198f,
        0.199f, 0.223f, 0.230f, 0.235f, 0.172f, 0.252f, 0.225f, 0.202f, 0.205f, 0.209f,
        0.230f, 0.235f, 0.247f, 0.234f, 0.212f, 0.216f, 0.239f, 0.240f, 0.245f, 0.286f,
        0.271f, 0.312f, 0.303f, 0.283f, 0.334f, 0.302f, 0.321f, 0.283f, 0.349f, 0.370f,
        0.366f, 0.397f, 0.104f, 0.119f, 0.145f, 0.154f, 0.170f, 0.190f, 0.185f, 0.178f,
        0.172f, 0.086f, 0.109f, 0.059f, 0.075f, 0.119f, 0.137f, 0.190f, 0.174f, 0.144f,
        0.163f, 0.217f, 0.147f, 0.161f, 0.829f, 0.849f, 0.860f, 0.854f, 0.875f, 0.860f,
        0.840f, 0.880f, 0.876f, 0.901f, 0.868f, 0.893f, 0.897f, 0.887f, 0.482f, 0.581f
    };
    public static readonly float[] WorldV = new float[]
    {
        0.306f, 0.300f, 0.287f, 0.493f, 0.265f, 0.175f, 0.645f, 0.158f, 0.163f, 0.179f,
        0.155f, 0.355f, 0.605f, 0.725f, 0.663f, 0.310f, 0.422f, 0.382f, 0.483f, 0.422f,
        0.505f, 0.708f, 0.342f, 0.350f, 0.370f, 0.240f, 0.205f, 0.235f, 0.208f, 0.226f,
        0.225f, 0.160f, 0.169f, 0.194f, 0.194f, 0.099f, 0.116f, 0.143f, 0.118f, 0.146f,
        0.173f, 0.182f, 0.200f, 0.212f, 0.246f, 0.194f, 0.169f, 0.218f, 0.206f, 0.191f,
        0.231f, 0.159f, 0.149f, 0.141f, 0.078f, 0.307f, 0.296f, 0.305f, 0.307f, 0.287f,
        0.320f, 0.347f, 0.367f, 0.341f, 0.405f, 0.283f, 0.245f, 0.254f, 0.256f, 0.257f,
        0.265f, 0.262f, 0.280f, 0.329f, 0.364f, 0.457f, 0.340f, 0.301f, 0.380f, 0.431f,
        0.394f, 0.476f, 0.277f, 0.311f, 0.274f, 0.323f, 0.394f, 0.450f, 0.497f, 0.539f,
        0.488f, 0.445f, 0.435f, 0.388f, 0.446f, 0.469f, 0.583f, 0.589f, 0.623f, 0.639f,
        0.646f, 0.616f, 0.513f, 0.597f, 0.403f, 0.434f, 0.442f, 0.358f, 0.370f, 0.378f,
        0.753f, 0.477f, 0.589f, 0.450f, 0.509f, 0.617f, 0.653f, 0.731f, 0.531f, 0.596f
    };

    [MenuItem("工具/现实锚点/生成面板到博物馆场景")]
    public static void BuildMenu()
    {
        if (EditorSceneManager.GetActiveScene().isDirty)
        {
            if (!EditorUtility.DisplayDialog("提示", "当前场景有未保存的修改，先生成面板会覆盖吗？\n（脚本会重新打开场景，未保存的改动会丢失）", "继续", "取消"))
                return;
        }
        Build();
    }

    // 命令行入口：Unity.exe -batchmode -projectPath ... -executeMethod RealityAnchorBuilder.BuildFromBatch -quit
    public static void BuildFromBatch()
    {
        Build();
    }

    // 把运行时程序集登记为 U# 程序集（等价于 Assets/Create/U# Assembly Definition）
    private static void EnsureUdonSharpAssembly()
    {
        const string udonAsmPath = "Assets/RealityAnchor/RealityAnchorUdonAssembly.asset";
        if (AssetDatabase.LoadAssetAtPath<UdonSharpAssemblyDefinition>(udonAsmPath) != null)
        {
            Debug.Log("[RA] U# 程序集标记已存在: " + udonAsmPath);
            return;
        }

        var asmDef = AssetDatabase.LoadAssetAtPath<AssemblyDefinitionAsset>("Assets/RealityAnchor/RealityAnchor.asmdef");
        if (asmDef == null)
        {
            Debug.LogError("[RA] 找不到 RealityAnchor.asmdef");
            return;
        }

        var ua = ScriptableObject.CreateInstance<UdonSharpAssemblyDefinition>();
        ua.sourceAssembly = asmDef;
        AssetDatabase.CreateAsset(ua, udonAsmPath);
        AssetDatabase.SaveAssets();
        Debug.Log("[RA] 已创建 U# 程序集标记: " + udonAsmPath);
    }

    // 命令行入口：只编译 UdonSharp 脚本，用来验证脚本是否符合 Udon 限制
    public static void CompileUdonFromBatch()
    {
        EnsureUdonSharpAssembly();
        AssetDatabase.Refresh();

        // 记录编译前的项目状态，便于判断 Compile 是否真的启动
        bool hasUnityErrors = false;
        var utilsType = typeof(UdonSharpEditorUtility).Assembly.GetType("UdonSharp.UdonSharpUtils");
        var mCheck = utilsType?.GetMethod("DoesUnityProjectHaveCompileErrors",
            System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
        if (mCheck != null) hasUnityErrors = (bool)mCheck.Invoke(null, null);
        var allPrograms = UdonSharpProgramAsset.GetAllUdonSharpPrograms();
        Debug.Log("[RA-U#] 编译前: Unity编译错误=" + hasUnityErrors + "，U# 程序资产总数=" + allPrograms.Length
            + "，isCompiling=" + UnityEditor.Compilation.CompilationPipeline.GetAssemblies().Length);

        // 详细体检：U# 是否识别了我们的程序集
        var defGuids = AssetDatabase.FindAssets("t:UdonSharpAssemblyDefinition");
        Debug.Log("[RA-U#体] U#定义资产数=" + defGuids.Length);
        foreach (var g in defGuids)
        {
            var p = AssetDatabase.GUIDToAssetPath(g);
            var d = AssetDatabase.LoadAssetAtPath<UdonSharpAssemblyDefinition>(p);
            Debug.Log("[RA-U#体] 定义 " + p + " -> asm=" + (d != null && d.sourceAssembly != null ? d.sourceAssembly.name : "null"));
        }

        var cuType = typeof(UdonSharpEditorUtility).Assembly.GetType("UdonSharp.Compiler.Udon.CompilerUdonInterface");
        if (cuType != null)
        {
            var asmProp = cuType.GetProperty("UdonSharpAssemblies", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
            var arr = asmProp?.GetValue(null) as System.Array;
            if (arr != null)
            {
                var names = new System.Text.StringBuilder();
                foreach (var a in arr) names.Append(((System.Reflection.Assembly)a).GetName().Name).Append(' ');
                Debug.Log("[RA-U#体] U#识别程序集: " + names);
            }
            else Debug.Log("[RA-U#体] 拿不到 UdonSharpAssemblies");
        }

        foreach (var cpAsm in UnityEditor.Compilation.CompilationPipeline.GetAssemblies(UnityEditor.Compilation.AssembliesType.Editor))
        {
            if (cpAsm.name == "ZSCR.RealityAnchor")
                Debug.Log("[RA-U#体] 编辑器侧程序集存在，源文件数=" + cpAsm.sourceFiles.Length);
        }

        UdonSharp.Compiler.UdonSharpCompilerV1.CompileSync(new UdonSharp.Compiler.UdonSharpCompileOptions { IsEditorBuild = true });
        AssetDatabase.SaveAssets();
        Debug.Log("[RA-U#] CompileSync 返回");

        // UdonSharpEditorCache 是 internal，用反射读编译诊断
        int errCount = 0;
        var cacheType = typeof(UdonSharpEditorUtility).Assembly.GetType("UdonSharpEditor.UdonSharpEditorCache");
        if (cacheType != null)
        {
            const System.Reflection.BindingFlags SF = System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static;
            const System.Reflection.BindingFlags IF = System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
            var instProp = cacheType.GetProperty("Instance", SF);
            object inst = instProp != null ? instProp.GetValue(null) : null;
            var diagProp = cacheType.GetProperty("LastCompileDiagnostics", IF);
            var diags = inst != null && diagProp != null ? diagProp.GetValue(inst) as System.Array : null;
            if (diags != null)
            {
                foreach (var d in diags)
                {
                    var t = d.GetType();
                    string sev = (t.GetField("severity", IF)?.GetValue(d) ?? "?").ToString();
                    string file = (t.GetField("file", IF)?.GetValue(d) ?? "").ToString();
                    string msg = (t.GetField("message", IF)?.GetValue(d) ?? "").ToString();
                    if (sev == "Error") errCount++;
                    Debug.Log("[RA-U#诊断] " + sev + " | " + file + " | " + msg);
                }
            }
            else Debug.Log("[RA-U#] 未拿到诊断信息 (cache=" + (inst != null) + ")");
        }
        Debug.Log("[RA-U#] 诊断错误数=" + errCount);

        string[] paths = new string[]
        {
            "Assets/RealityAnchor/RAS_LocationPanel.asset",
            "Assets/RealityAnchor/RAS_Button.asset"
        };
        foreach (var p in paths)
        {
            var pa = AssetDatabase.LoadAssetAtPath<UdonSharpProgramAsset>(p);
            if (pa == null) { Debug.LogError("[RA-U#] 程序资产缺失: " + p); continue; }
            var so = new SerializedObject(pa);
            var pAsm = so.FindProperty("udonAssembly");
            var pErr = so.FindProperty("assemblyError");
            int asmLen = pAsm != null && pAsm.stringValue != null ? pAsm.stringValue.Length : -1;
            string err = (pErr != null && !string.IsNullOrEmpty(pErr.stringValue)) ? pErr.stringValue : "无";
            Debug.Log("[RA-U#] " + pa.name + " udonAssembly长度=" + asmLen + " assemblyError=" + err);
        }
        Debug.Log("[RA-U#] 编译流程结束");
    }

    // 命令行入口：打印 [现实锚点] 的层级结构，确认是不是一个整体
    public static void DumpHierarchyFromBatch()
    {
        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var root = GameObject.Find(RootName);
        if (root == null)
        {
            Debug.LogError("[RA树] 场景里找不到 " + RootName);
            return;
        }
        Debug.Log("[RA树] 根节点 " + root.name + " 世界坐标=" + root.transform.position + " 旋转=" + root.transform.eulerAngles + " 缩放=" + root.transform.localScale);
        DumpChildren(root.transform, 1);
        Debug.Log("[RA树] 结束");
    }

    private static void DumpChildren(Transform t, int depth)
    {
        for (int i = 0; i < t.childCount; i++)
        {
            var c = t.GetChild(i);
            string pad = new string(' ', depth * 2);
            Debug.Log("[RA树] " + pad + c.name + "  局部坐标=" + c.localPosition + " 组件=" + c.GetComponents<Component>().Length);
            DumpChildren(c, depth + 1);
        }
    }

    private static void Build()
    {
        string projRoot = Directory.GetParent(Application.dataPath).FullName;
        string sceneAbs = Path.Combine(Application.dataPath, "Scenes/VRCDefaultWorldScene.unity");
        if (!File.Exists(sceneAbs))
        {
            Debug.LogError("[RA] 找不到场景: " + sceneAbs);
            return;
        }

        // 1) 备份场景
        string bkDir = Path.Combine(projRoot, "SceneBackup");
        Directory.CreateDirectory(bkDir);
        string stamp = System.DateTime.Now.ToString("yyyyMMdd_HHmmss");
        string bkPath = Path.Combine(bkDir, "VRCDefaultWorldScene_" + stamp + ".unity");
        File.Copy(sceneAbs, bkPath, true);
        File.Copy(sceneAbs + ".meta", bkPath + ".meta", true);
        Debug.Log("[RA] 场景已备份: " + bkPath);

        // 2) 打开场景
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        // 如果场景里已经有旧面板，记住它被拖到的位置，重建时沿用
        var old = GameObject.Find(RootName);
        bool keepPlacement = false;
        Vector3 keepPos = Vector3.zero;
        Quaternion keepRot = Quaternion.identity;
        if (old != null)
        {
            keepPlacement = true;
            keepPos = old.transform.position;
            keepRot = old.transform.rotation;
            Object.DestroyImmediate(old);
            Debug.Log("[RA] 已移除上一次生成的 " + RootName + "，沿用它的位置 " + keepPos);
        }

        var font = EnsurePanelFont();
        if (font == null) font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);

        if (!AssetDatabase.IsValidFolder(MatDir))
            AssetDatabase.CreateFolder("Assets/RealityAnchor", "Materials");

        var panelMat = MakeMat("RA_Panel", new Color(0.10f, 0.12f, 0.17f), 0f);
        var mapMat = MakeMapMat();
        var hlMat = MakeHlMat();

        // 省份数据：既用来写文字（省名），也用来给 52 个城市算出各自落在哪个省
        var provs = RAMapTexture.LoadProvinces(Path.Combine(projRoot, "MapData", "china_prov.txt"));
        var provNames = RAMapTexture.ProvinceNames(provs);
        var cityProv = new int[Cities.Length];
        int missProv = 0;
        for (int i = 0; i < Cities.Length; i++)
        {
            cityProv[i] = RAMapTexture.PointInProvinces(provs, Lats[i], Lons[i]);
            if (cityProv[i] < 0) { missProv++; Debug.LogWarning("[RA] 城市 " + Cities[i] + " 没落进任何省"); }
        }
        Debug.Log("[RA] 省份 " + provNames.Count + " 个，城市归属缺失 " + missProv + " 个");

        // 每个省在图上的标注点（RAMapTexture 跑出来的像素重心），文字就摆那儿
        var anchors = LoadProvAnchors(Path.Combine(projRoot, "MapData", "prov_anchors.txt"));
        var provLats = new float[provNames.Count];
        var provLons = new float[provNames.Count];
        int missAnchor = 0;
        for (int i = 0; i < provNames.Count; i++)
        {
            Vector2 a;
            if (anchors.TryGetValue(provs[i].code, out a)) { provLons[i] = a.x; provLats[i] = a.y; }
            else { missAnchor++; provLons[i] = 0f; provLats[i] = 0f; }
        }
        if (missAnchor > 0) Debug.LogWarning("[RA] 缺标注锚点的省=" + missAnchor + "（先跑 RAMapTexture.RunFromBatch）");

        // 3) 出生点定位
        var spawn = GameObject.Find("VRCWorld");
        Vector3 sp = Vector3.zero;
        Quaternion sr = Quaternion.identity;
        if (spawn != null)
        {
            sp = spawn.transform.position;
            sr = spawn.transform.rotation;
        }
        Vector3 fwd = sr * Vector3.forward;
        if (fwd.sqrMagnitude < 0.001f) fwd = Vector3.forward;
        fwd.y = 0f;
        fwd = fwd.normalized;

        Vector3 panelPos = sp + fwd * 2.4f + Vector3.up * 1.5f;
        Quaternion panelRot = Quaternion.LookRotation(-fwd, Vector3.up);
        if (keepPlacement)
        {
            panelPos = keepPos;
            panelRot = keepRot;
            panelPos.x = PanelX;
            // 面板长高以后把中心抬起来，保证下沿离地 0.30m（原来的 1.5m 中心对新高度会贴地）
            panelPos.y = 0.26f + (MapH + 0.04f) * 0.5f;
        }
        Debug.Log("[RA] VRCWorld=" + (spawn != null ? "找到" : "未找到") + " pos=" + sp + " fwd=" + fwd + " 面板落点=" + panelPos + (keepPlacement ? "（沿用旧位置）" : ""));

        // 4) 根节点
        var rootGo = new GameObject(RootName);
        rootGo.transform.position = panelPos;
        rootGo.transform.rotation = panelRot;

        // 面板容器：缩放必须是 1，否则文字和按钮会继承底板的非等比缩放被拉歪
        var panelGo = new GameObject("面板");
        panelGo.transform.SetParent(rootGo.transform, false);
        panelGo.transform.localPosition = Vector3.zero;
        panelGo.transform.localRotation = Quaternion.identity;
        panelGo.transform.localScale = Vector3.one;

        // ---- 一块铺满面板的中国地图（含省级界线）+ 省份框选层 + 图上的位置文字 ----
        float boardH = MapH + 0.04f;
        var boardGo = MakeCube(panelGo.transform, "底板", new Vector3(0f, 0f, -0.030f),
            new Vector3(MapW + 0.04f, boardH, 0.03f), panelMat);
        var boardCol = boardGo.GetComponent<Collider>();
        if (boardCol != null) Object.DestroyImmediate(boardCol);

        var mapGroup = new GameObject("地图");
        mapGroup.transform.SetParent(panelGo.transform, false);
        mapGroup.transform.localPosition = Vector3.zero;
        mapGroup.transform.localRotation = Quaternion.identity;
        mapGroup.transform.localScale = Vector3.one;

        // 地图面不要碰撞体：这块板子不参与任何点击/交互，玩家进房间脚本自动跑
        var mapFace = MakeCube(mapGroup.transform, "地图面", Vector3.zero, new Vector3(MapW, MapH, 0.004f), mapMat);
        var mapCol = mapFace.GetComponent<Collider>();
        if (mapCol != null) Object.DestroyImmediate(mapCol);

        // 省份框选层：和地图面同样大小一张透明片，材质里 _Index 决定圈哪个省
        var hlGo = MakeCube(mapGroup.transform, "省份框选", new Vector3(0f, 0f, 0.005f),
            new Vector3(MapW, MapH, 0.004f), hlMat);
        var hlCol = hlGo.GetComponent<Collider>();
        if (hlCol != null) Object.DestroyImmediate(hlCol);
        var hlRenderer = hlGo.GetComponent<MeshRenderer>();

        // 图上每人一行字：位置文字1..N（房间里每个人占一行），运行时按各自定位摆到省份上
        const int SlotCount = 16;
        var labels = new TextMeshPro[SlotCount];
        var labelTs = new Transform[SlotCount];
        for (int i = 0; i < SlotCount; i++)
        {
            var t = MakeLabel(mapGroup.transform, "位置文字" + (i + 1), "", font,
                new Vector3(0f, 0f, 0.012f), MapW - 0.10f, 0.10f, 140, TextAlignmentOptions.Center,
                new Color(0.80f, 0.07f, 0.06f));
            // 楷体笔画细，小字号下发虚：粗体（faux bold）最有效，比描边干净
            t.fontStyle = FontStyles.Bold;
            labels[i] = t;
            labelTs[i] = t.transform;
        }
        var textMat = MakeTextMat(labels[0].fontSharedMaterial);
        if (textMat != null) for (int i = 0; i < SlotCount; i++) labels[i].fontSharedMaterial = textMat;

        // ---- 右侧并排：国家标准世界地图（开加速器落在境外的玩家显示在这张图上）----
        var worldMat = MakeWorldMat();
        var worldGroup = new GameObject("世界地图");
        worldGroup.transform.SetParent(panelGo.transform, false);
        // 放在玩家正面看过去的右手边（面板本身转了 180°，局部 -X 才是视觉右侧）
        worldGroup.transform.localPosition = new Vector3(-(MapW + WorldGap + WorldW) * 0.5f, 0f, 0f);
        worldGroup.transform.localRotation = Quaternion.identity;
        worldGroup.transform.localScale = Vector3.one;

        float worldBoardH = WorldH + 0.04f;
        var wBoardGo = MakeCube(worldGroup.transform, "世界底板", new Vector3(0f, 0f, -0.030f),
            new Vector3(WorldW + 0.04f, worldBoardH, 0.03f), panelMat);
        var wBoardCol = wBoardGo.GetComponent<Collider>();
        if (wBoardCol != null) Object.DestroyImmediate(wBoardCol);

        // 用 Quad 而不是 Cube：Cube 的背面是镜像的，标准地图上那一堆国名注记会变成反字。
        // Quad 正面朝玩家，贴图原样显示。
        var wFaceGo = MakeQuad(worldGroup.transform, "世界图面", new Vector3(0f, 0f, 0.002f),
            new Vector2(WorldW, WorldH), worldMat);
        var wFaceCol = wFaceGo.GetComponent<Collider>();
        if (wFaceCol != null) Object.DestroyImmediate(wFaceCol);

        // 世界图和水左边那块一样接满 16 行：房间上限 16 人，理论上可以全员都在境外
        const int WorldSlots = 16;
        var wLabels = new TextMeshPro[WorldSlots];
        var wLabelTs = new Transform[WorldSlots];
        for (int i = 0; i < WorldSlots; i++)
        {
            var t = MakeLabel(worldGroup.transform, "世界位置文字" + (i + 1), "", font,
                new Vector3(0f, 0f, 0.012f), WorldW - 0.10f, 0.10f, 140, TextAlignmentOptions.Center,
                new Color(0.80f, 0.07f, 0.06f));
            t.fontStyle = FontStyles.Bold;
            if (textMat != null) t.fontSharedMaterial = textMat;
            wLabels[i] = t;
            wLabelTs[i] = t.transform;
        }

        // ---- 左侧：每人自己的「显示我的位置」开关（默认关，玩家点了才把自己显示到地图上）----
        // 圆角卡片 + 药丸轨道 + 圆形旋钮 + 文字（贴图走 RA/SwitchUI 裁切圆角；轨道由脚本改 _Color 表示开/关）
        var swCardMat = MakeSwitchMat("RA_SwitchCard", "Assets/RealityAnchor/Textures/RA_SwitchCard.png", Color.white, 0);
        var swTrackMat = MakeSwitchMat("RA_SwitchTrack", "Assets/RealityAnchor/Textures/RA_SwitchTrack.png", new Color(0.09f, 0.115f, 0.16f, 1f), 1);
        var swKnobMat = MakeSwitchMat("RA_SwitchKnob", "Assets/RealityAnchor/Textures/RA_SwitchKnob.png", Color.white, 2);

        var switchGo = new GameObject("显示开关");
        switchGo.transform.SetParent(panelGo.transform, false);
        switchGo.transform.localPosition = new Vector3(SwitchX, SwitchY, 0.015f);
        switchGo.transform.localRotation = Quaternion.identity;
        switchGo.transform.localScale = Vector3.one;

        var swCard = MakeQuad(switchGo.transform, "开关卡片", new Vector3(0f, 0f, 0f),
            new Vector2(SwitchW, SwitchH), swCardMat);
        Object.DestroyImmediate(swCard.GetComponent<Collider>());
        var swTrack = MakeQuad(switchGo.transform, "开关轨道", new Vector3(0f, SwitchTrackY, 0.006f),
            new Vector2(0.24f, 0.115f), swTrackMat);
        Object.DestroyImmediate(swTrack.GetComponent<Collider>());
        var swTrackRenderer = swTrack.GetComponent<Renderer>();
        var swKnob = MakeQuad(switchGo.transform, "开关滑块", new Vector3(SwitchOffX, SwitchTrackY, 0.012f),
            new Vector2(SwitchKnobD, SwitchKnobD), swKnobMat);
        Object.DestroyImmediate(swKnob.GetComponent<Collider>());
        var swLabel = MakeLabel(switchGo.transform, "开关文字", "显示我的位置", font,
            new Vector3(0f, SwitchLabelY, 0.016f), 0.30f, 0.08f, 118, TextAlignmentOptions.Center,
            new Color(0.92f, 0.94f, 0.98f));
        swLabel.fontStyle = FontStyles.Bold;
        if (textMat != null) swLabel.fontSharedMaterial = textMat;

        // 4.5) 批处理模式不会自动生成 U# 程序资产，这里手动补齐
        EnsureUdonSharpAssembly();
        EnsureProgramAsset<RAS_LocationPanel>();
        EnsureProgramAsset<RAS_PlayerSlot>();
        EnsureProgramAsset<RAS_Button>();

        // 4.6) 区县表：直辖市区县 + 兰州/白银区县（北京16 天津16 上海16 重庆37 兰州8 白银5 = 98）
        string[] districtNames; int[] districtCityIdx; string[] districtAliasText; int[] districtAliasIdx;
        GetDistrictTables(out districtNames, out districtCityIdx, out districtAliasText, out districtAliasIdx);
        Debug.Log("[RA] 区县表 " + districtNames.Length + " 个（北京16/天津16/上海16/重庆37/兰州8/白银5），别名 " + districtAliasText.Length + " 条");

        // 5) 玩家槽：每个槽由一名玩家占住，槽的拥有者自己查 IP 再把结果同步给所有人
        var slotBehaviours = new RAS_PlayerSlot[SlotCount];
        for (int i = 0; i < SlotCount; i++)
        {
            var slotGo = new GameObject("玩家槽" + (i + 1));
            slotGo.transform.SetParent(rootGo.transform, false);
            var sb = slotGo.AddUdonSharpComponent<RAS_PlayerSlot>();
            sb.apiUrl = new VRCUrl("https://ipwho.is/");
            sb.apiUrl2 = new VRCUrl("https://api.ip.sb/geoip/");
            // 第三源：纯真 IP 库，只给国内结果做城市级复核（ipwho.is 常把包头这类城市标成省会）
            sb.apiUrl3 = new VRCUrl("https://ip.zxinc.org/api.php?type=json");
            // 第四源：ipip.net，免参数直接返回本机 IP 的中文省市（纯真对移动网段只记到省会时靠它分到白银这类真实地市）
            sb.apiUrl4 = new VRCUrl("https://myip.ipip.net/");
            sb.cityNames = Cities;
            sb.cityLats = Lats;
            sb.cityLons = Lons;
            sb.cityProvIdx = cityProv;
            sb.districtNames = districtNames;
            sb.districtCityIdx = districtCityIdx;
            sb.districtAliasText = districtAliasText;
            sb.districtAliasIdx = districtAliasIdx;
            sb.provLats = provLats;
            sb.provLons = provLons;
            sb.cityKeys = CityKeys;
            sb.cityKeys2 = CityKeys2;
            sb.provKeys = ProvKeys;
            sb.provKeys2 = ProvKeys2;
            sb.countryCodes = WorldCodes;
            slotBehaviours[i] = sb;
        }

        // 6) 面板脚本
        var panel = panelGo.AddUdonSharpComponent<RAS_LocationPanel>();
        panel.labels = labels;
        panel.labelT = labelTs;
        panel.slots = slotBehaviours;
        panel.body = labels[0];
        panel.bodyT = labelTs[0];
        panel.apiUrl = new VRCUrl("https://ipwho.is/");
        panel.cityNames = Cities;
        panel.cityLats = Lats;
        panel.cityLons = Lons;
        panel.cityProvIdx = cityProv;
        panel.districtNames = districtNames;
        panel.districtCityIdx = districtCityIdx;
        panel.provNames = provNames.ToArray();
        panel.provShort = provNames.ConvertAll(ShortProvName).ToArray();
        panel.provHl = hlRenderer;
        panel.provLats = provLats;
        panel.provLons = provLons;
        panel.selfTest = SelfTestOn;
        panel.mapWidth = MapW;
        panel.mapHeight = MapH;
        panel.lonMin = (float)RAMapTexture.LonMin;
        panel.lonMax = (float)RAMapTexture.LonMax;
        panel.latMin = (float)RAMapTexture.LatMin;
        panel.latMax = (float)RAMapTexture.LatMax;
        panel.worldLabels = wLabels;
        panel.worldLabelT = wLabelTs;
        panel.worldMapWidth = WorldW;
        panel.worldMapHeight = WorldH;
        panel.worldNames = WorldNames;
        panel.worldU = WorldU;
        panel.worldV = WorldV;
        panel.swKnob = swKnob.transform;
        panel.swLamp = swTrackRenderer;

        // 6.1) 开关交互：Collider + UdonBehaviour 在同一个物体上（新版 SDK 的 VRCInteractable 已是抽象类，
        //      交互 = 碰撞体 + UdonBehaviour 的 Interact 事件；交互提示文字填在 UdonBehaviour.interactText）。
        //      点一下 → RAS_Button.Interact → 面板 ToggleMyShow()（翻转我自己槽上的 showMe）
        var swCol = switchGo.AddComponent<BoxCollider>();
        swCol.center = new Vector3(0f, 0f, 0.02f);
        swCol.size = new Vector3(0.36f, 0.48f, 0.07f);
        var swButton = switchGo.AddUdonSharpComponent<RAS_Button>();
        swButton.target = panel;
        swButton.eventName = "ToggleMyShow";
        var swUb = switchGo.GetComponent<UdonBehaviour>();
        if (swUb != null)
        {
            var swUbSo = new SerializedObject(swUb);
            SetString(swUbSo, "interactText", "显示我的位置");
            SetFloat(swUbSo, "proximity", 1.5f);
            swUbSo.ApplyModifiedPropertiesWithoutUndo();
        }
        else Debug.LogError("[RA] 开关没有 UdonBehaviour，点了没反应");

        // 6.5) 把 U# 组件上的字段值写进 Udon 程序变量。
        // 不写的话运行时会读到 null（target=null → 点按钮直接空转；body=null → 文字刷不出来）
        int synced = 0;
        foreach (var proxy in rootGo.GetComponentsInChildren<UdonSharpBehaviour>(true))
        {
            if (proxy == null) continue;
            try { UdonSharpEditorUtility.CopyProxyToUdon(proxy); synced++; }
            catch (System.Exception e) { Debug.LogError("[RA] 同步失败 " + proxy.name + ": " + e.Message); }
        }
        Debug.Log("[RA] U# 字段已同步到 Udon 程序变量: " + synced + " 个");

        // 7) 保存
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log("[RA] 生成完成：" + RootName + " 位置 " + panelPos + "，地图 " + MapW + "x" + MapH + "m"
            + "，底板 " + (MapW + 0.04f) + "x" + boardH + "m（左侧含「显示我的位置」开关，默认关闭），城市表 " + Cities.Length + " 条，区县表 " + districtNames.Length + " 条（京津沪渝 + 兰州/白银）");
    }

    // 地图面在世界里的尺寸：宽度 2.2m，高度按贴图比例（4096x2920）算
    // 自检开关：只在跑 Play 自测时临时打开
    private const bool SelfTestOn = false;

    private const float MapW = 2.2f;
    // 面板挂在那面 17m 宽、4.96m 高的墙上；整块（中国图+世界图）右边不能越过墙边
    private const float PanelX = 4.85f;
    private const float MapH = MapW * (float)RAMapTexture.OutH / (float)RAMapTexture.OutW;

    // 右侧并排一块国家标准世界地图（境外玩家落在这张图上）。
    // 高度跟中国图取齐，两块板等高并排，视觉上是"一套展板"。
    private const float WorldH = MapH;
    private const float WorldW = MapH * 1600f / 994f;
    private const float WorldGap = 0.06f;

    // 面板左侧的「显示我的位置」开关：卡片中心（面板局部坐标，局部 +X 是玩家看到的左手边）。
    // 中国图底板左缘在 x=+1.12，开关放 +1.36（留 7cm 缝），再往左是整面空墙。
    private const float SwitchX = 1.36f;
    private const float SwitchY = -0.06f;
    private const float SwitchW = 0.34f;       // 卡片宽
    private const float SwitchH = 0.46f;       // 卡片高（680×920 贴图）
    private const float SwitchTrackY = 0.075f; // 药丸轨道中心高度
    private const float SwitchLabelY = -0.115f;// 文字中心高度
    private const float SwitchKnobD = 0.092f;  // 旋钮直径
    private const float SwitchOffX = 0.062f;   // 滑块停左 = 关
    private const float SwitchOnX = -0.062f;   // 滑块停右 = 开

    // 读 RAMapTexture 写出来的省级标注锚点：adcode|省名|lon,lat
    private static Dictionary<string, Vector2> LoadProvAnchors(string path)
    {
        var map = new Dictionary<string, Vector2>();
        if (!File.Exists(path)) { Debug.LogError("[RA] 找不到 " + path); return map; }
        foreach (var raw in File.ReadAllLines(path))
        {
            if (string.IsNullOrWhiteSpace(raw)) continue;
            var parts = raw.Split('|');
            if (parts.Length < 3) continue;
            var ll = parts[2].Split(',');
            if (ll.Length < 2) continue;
            float lon, lat;
            if (!float.TryParse(ll[0], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out lon)) continue;
            if (!float.TryParse(ll[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out lat)) continue;
            map[parts[0]] = new Vector2(lon, lat);
        }
        return map;
    }

    // 甘肃省 → 甘肃，内蒙古自治区 → 内蒙古，香港特别行政区 → 香港
    public static string ShortProvName(string full)
    {
        if (string.IsNullOrEmpty(full)) return "";
        string[] tails = new string[] { "维吾尔自治区", "壮族自治区", "回族自治区", "特别行政区", "自治区", "省", "市" };
        foreach (var t in tails)
        {
            if (full.EndsWith(t)) return full.Substring(0, full.Length - t.Length);
        }
        return full;
    }

    // 场景里显示的第一帧文案（运行时 Start 会立刻接管）
    private static string InitialText()
    {
        return "定位中……";
    }

    // 预览/预烘字体用的文本：把四种状态的文案都拼进来，保证图集里字够用
    private static string BuildPreviewText()
    {
        return "定位中……\n定位失败 点重新定位 点确定使用\n"
            + "你在这里：乌鲁木齐 23:59 选择：\n"
            + "白银 兰州 庆阳 天水 平凉 定西 武威 张掖 酒泉 嘉峪关 "
            + "重新定位 上一个 下一个 确定 ";
    }

    // 批处理模式下 U# 不会自动为脚本生成程序资产，这里补齐
    private static void EnsureProgramAsset<T>() where T : UdonSharpBehaviour
    {
        var ty = typeof(T);
        ResetLookups();
        var existing = UdonSharpProgramAsset.GetProgramAssetForClass(ty);
        if (existing != null)
        {
            Debug.Log("[RA] 程序资产已存在: " + AssetDatabase.GetAssetPath(existing) + " (" + ty.Name + ")");
            return;
        }

        MonoScript script = null;
        foreach (var guid in AssetDatabase.FindAssets("t:MonoScript", new string[] { "Assets/RealityAnchor" }))
        {
            var ms = AssetDatabase.LoadAssetAtPath<MonoScript>(AssetDatabase.GUIDToAssetPath(guid));
            if (ms != null && ms.GetClass() == ty) { script = ms; break; }
        }
        if (script == null)
        {
            Debug.LogError("[RA] 找不到脚本 MonoScript: " + ty.Name);
            return;
        }

        string path = "Assets/RealityAnchor/" + ty.Name + ".asset";
        if (AssetDatabase.LoadAssetAtPath<UdonSharpProgramAsset>(path) != null)
            AssetDatabase.DeleteAsset(path);

        var asset = ScriptableObject.CreateInstance<UdonSharpProgramAsset>();
        asset.sourceCsScript = script;
        AssetDatabase.CreateAsset(asset, path);
        AssetDatabase.ImportAsset(path);
        AssetDatabase.SaveAssets();
        ResetLookups();
        Debug.Log("[RA] 已创建程序资产: " + path + " (script=" + script.name + ")");
    }

    private static void ResetLookups()
    {
        var m = typeof(UdonSharpEditorUtility).GetMethod("ResetCaches",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
        if (m != null) m.Invoke(null, null);
    }

    // 用 SerializedObject 改字段，避免 SDK 字段名变动导致编译不过
    private static void SetFloat(SerializedObject so, string name, float v)
    {
        var p = so.FindProperty(name);
        if (p != null && p.propertyType == SerializedPropertyType.Float) p.floatValue = v;
    }

    private static void SetBool(SerializedObject so, string name, bool v)
    {
        var p = so.FindProperty(name);
        if (p != null && p.propertyType == SerializedPropertyType.Boolean) p.boolValue = v;
    }

    private static void SetString(SerializedObject so, string name, string v)
    {
        var p = so.FindProperty(name);
        if (p != null && p.propertyType == SerializedPropertyType.String) p.stringValue = v;
    }

    private static void EnsureFolder(string path)
    {
        if (!AssetDatabase.IsValidFolder(path))
        {
            string parent = Path.GetDirectoryName(path).Replace("\\", "/");
            string leaf = Path.GetFileName(path);
            AssetDatabase.CreateFolder(parent, leaf);
        }
    }

    // 专门给面板做一套字体：把用到的汉字预烘进 2048 图集。
    // 原来那张 SIMKAI SDF 是 1024 图集、90 号点、里面已经有 131 个字，再往里加 50 多个汉字基本加不进去，
    // 结果就是文字网格只生成了一小部分，看起来“没有字”。
    private const string FontSrcPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/SIMKAI.TTF";
    private const string RaFontPath = "Assets/RealityAnchor/Fonts/RA_SIMKAI SDF.asset";

    private static TMP_FontAsset EnsurePanelFont()
    {
        EnsureFolder("Assets/RealityAnchor/Fonts");
        string pool = BuildGlyphPool();

        var fa = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(RaFontPath);
        bool ok = false;
        string missing = "";
        if (fa != null)
        {
            ok = fa.TryAddCharacters(pool, out missing);
            if (!ok || !string.IsNullOrEmpty(missing))
            {
                // 图集已经塞不进去了（典型症状：缺字=400多个）。整张删掉重建，比重试有效。
                Debug.Log("[RA] 字体加字失败（缺字 " + (missing == null ? 0 : missing.Length) + " 个），删除重建 " + RaFontPath);
                AssetDatabase.DeleteAsset(RaFontPath);
                fa = null;
            }
        }

        if (fa == null)
        {
            fa = CreateRaFont();
            if (fa == null) return null;
            ok = fa.TryAddCharacters(pool, out missing);
        }

        if (fa.atlasTexture != null) fa.atlasTexture.Apply(false, false);
        EditorUtility.SetDirty(fa);
        AssetDatabase.SaveAssets();
        Debug.Log("[RA] 字体预烘 " + pool.Length + " 字符: ok=" + ok
            + "，缺字=" + (string.IsNullOrEmpty(missing) ? "无" : missing.Length + "个 " + missing));
        return fa;
    }

    private static TMP_FontAsset CreateRaFont()
    {
        var ttf = AssetDatabase.LoadAssetAtPath<Font>(FontSrcPath);
        if (ttf == null) { Debug.LogError("[RA] 找不到源字体 " + FontSrcPath); return null; }
        // 城市表扩到 132 条后要烘的字约 850 个，2048² 装不下（会缺字），图集升到 4096²
        var fa = TMP_FontAsset.CreateFontAsset(ttf, 60, 6, UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA,
            4096, 4096, AtlasPopulationMode.Dynamic, false);
        if (fa == null) { Debug.LogError("[RA] 创建字体资产失败"); return null; }
        fa.name = "RA_SIMKAI SDF";
        AssetDatabase.CreateAsset(fa, RaFontPath);
        if (fa.atlasTextures != null)
        {
            for (int i = 0; i < fa.atlasTextures.Length; i++)
            {
                var tex = fa.atlasTextures[i];
                if (tex != null && !AssetDatabase.Contains(tex))
                {
                    tex.name = fa.name + " Atlas " + i;
                    AssetDatabase.AddObjectToAsset(tex, fa);
                }
            }
        }
        if (fa.material != null && !AssetDatabase.Contains(fa.material))
        {
            fa.material.name = fa.name + " Material";
            AssetDatabase.AddObjectToAsset(fa.material, fa);
        }
        AssetDatabase.SaveAssets();
        Debug.Log("[RA] 已创建面板专用字体: " + RaFontPath);
        return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(RaFontPath);
    }

    private static string BuildGlyphPool()
    {
        var sb = new System.Text.StringBuilder();
        sb.Append(" 0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz:.,/+-()%·—、。，：；！？「」（）…\n");
        sb.Append("现实锚点正在获取你的位置只精确定位到城市不会上传任何服务器");
        sb.Append("自动失败原因常见解决办法在设置里打开允许不受信任的链接否则地图读不到接口检查网络能否访问也可以点下面上一个下一个手动选确定使用");
        sb.Append("选择坐标第个换在这里来源时间显示级别重新可未知");
        sb.Append("\u4E2D\u56FD");
        sb.Append("返回内容无法解析格式异常服务未配置地址");
        sb.Append("定位中定位失败位置未知 ·");
        sb.Append("显示我的位置开关");
        sb.Append("境外网络加速器出口节点日本韩国新加坡美国越南泰国英国德国法国澳大利亚加拿大");
        sb.Append("张氏传人"); // 预览图里会用到
        for (int i = 0; i < Cities.Length; i++) sb.Append(Cities[i]);

        // 直辖市区县名（显示「重庆 渝中区 · 名字」用）也要预烘，像 碚/綦/璧/潼/涪/黔 这些字城市表里没有
        string[] dNames; int[] dCity; string[] dAliasText; int[] dAliasIdx;
        GetDistrictTables(out dNames, out dCity, out dAliasText, out dAliasIdx);
        for (int i = 0; i < dNames.Length; i++) sb.Append(dNames[i]);

        // 省名（全称 + 简称）都得预烘，运行时不会再为中文动态加字
        string projRoot = Directory.GetParent(Application.dataPath).FullName;
        var provs = RAMapTexture.LoadProvinces(Path.Combine(projRoot, "MapData", "china_prov.txt"));
        foreach (var g in provs)
        {
            sb.Append(g.name);
            sb.Append(ShortProvName(g.name));
        }
        // 世界地图上的国名（境外玩家显示）
        if (WorldNames != null) for (int i = 0; i < WorldNames.Length; i++) sb.Append(WorldNames[i]);
        return sb.ToString();
    }

    // 地图材质：Unlit/Transparent + 透明底的中国地图贴图
    private static Material MakeMapMat()
    {
        EnsureFolder(MatDir);
        string path = MatDir + "/RA_Map.mat";
        AssetDatabase.DeleteAsset(path);
        var sh = Shader.Find("Unlit/Transparent");
        if (sh == null) sh = Shader.Find("Sprites/Default");
        if (sh == null) sh = Shader.Find("Unlit/Color");
        var m = new Material(sh);
        m.name = "RA_Map";
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/RealityAnchor/Textures/RA_ChinaMap.png");
        if (tex == null) Debug.LogError("[RA] 找不到地图贴图 Assets/RealityAnchor/Textures/RA_ChinaMap.png");
        if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", tex);
        m.mainTexture = tex;
        if (m.HasProperty("_Color")) m.SetColor("_Color", Color.white);
        AssetDatabase.CreateAsset(m, path);
        return AssetDatabase.LoadAssetAtPath<Material>(path);
    }

    // 世界地图材质：不透明底图，用 Unlit/Texture 保证印刷色还原
    private static Material MakeWorldMat()
    {
        EnsureFolder(MatDir);
        string path = MatDir + "/RA_World.mat";
        AssetDatabase.DeleteAsset(path);
        var sh = Shader.Find("Unlit/Texture");
        if (sh == null) sh = Shader.Find("Unlit/Transparent");
        if (sh == null) sh = Shader.Find("Unlit/Color");
        var m = new Material(sh);
        m.name = "RA_World";
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/RealityAnchor/Textures/RA_WorldMap.png");
        if (tex == null) Debug.LogError("[RA] 找不到世界地图贴图 Assets/RealityAnchor/Textures/RA_WorldMap.png");
        if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", tex);
        m.mainTexture = tex;
        if (m.HasProperty("_Color")) m.SetColor("_Color", Color.white);
        AssetDatabase.CreateAsset(m, path);
        return AssetDatabase.LoadAssetAtPath<Material>(path);
    }

    // 省份高亮材质：跑自定义着色器，用"省份编号图"的 R 通道做掩码，_Index 决定染哪个省
    private static Material MakeHlMat()
    {
        EnsureFolder(MatDir);
        string path = MatDir + "/RA_ProvHL.mat";
        AssetDatabase.DeleteAsset(path);
        var sh = Shader.Find("RA/ProvinceHighlight");
        if (sh == null)
        {
            Debug.LogError("[RA] 找不到着色器 RA/ProvinceHighlight（检查 Assets/RealityAnchor/Shaders/RA_ProvinceHL.shader）");
            return null;
        }
        var m = new Material(sh);
        m.name = "RA_ProvHL";
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/RealityAnchor/Textures/RA_ChinaProv.png");
        if (tex == null) Debug.LogError("[RA] 找不到省份编号图 Assets/RealityAnchor/Textures/RA_ChinaProv.png（先跑 RAMapTexture.RunFromBatch）");
        m.SetTexture("_MainTex", tex);
        // 边界距离场：描边宽度的来源，缺了它框线就画不出来（以前每次重建都把它弄丢）
        var dist = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/RealityAnchor/Textures/RA_ChinaDist.png");
        if (dist != null)
        {
            m.SetTexture("_DistTex", dist);
            m.SetFloat("_DistScale", RAMapTexture.DistScale);
            m.SetFloat("_Width", 20.0f);
        }
        else
        {
            Debug.LogWarning("[RA] 找不到边界距离场 RA_ChinaDist.png，框线会退回粗暴版本（先跑 RAMapTexture.RunFromBatch）");
            m.SetFloat("_Width", 20.0f);
        }
        for (int i = 0; i < 8; i++) m.SetFloat("_Index" + i, -100f);
        m.SetColor("_Color", new Color(0.05f, 0.05f, 0.06f, 1f));
        m.renderQueue = 3100;
        AssetDatabase.CreateAsset(m, path);
        return AssetDatabase.LoadAssetAtPath<Material>(path);
    }

    // 面板文字的材质：复制字体自带的 SDF 材质，改成能描边的版本并抬到框选线上层
    private static Material MakeTextMat(Material srcFontMat)
    {
        if (srcFontMat == null) { Debug.LogError("[RA] 文字材质来源为空"); return null; }
        EnsureFolder(MatDir);
        string path = MatDir + "/RA_Text.mat";
        AssetDatabase.DeleteAsset(path);
        var m = new Material(srcFontMat);
        m.name = "RA_Text";
        var sdf = Shader.Find("TextMeshPro/Distance Field");
        if (sdf != null) m.shader = sdf;
        else Debug.LogWarning("[RA] 找不到 TextMeshPro/Distance Field，描边可能不生效");
        if (m.HasProperty("_OutlineColor")) m.SetColor("_OutlineColor", new Color(0.60f, 0.05f, 0.04f, 1f));
        if (m.HasProperty("_OutlineWidth")) m.SetFloat("_OutlineWidth", 0f);
        // 白色柔光底衬：字压在粗黑省界上时也能看清
        if (m.HasProperty("_UnderlayColor"))
        {
            m.EnableKeyword("UNDERLAY_ON");
            m.SetColor("_UnderlayColor", new Color(1f, 1f, 1f, 0.85f));
            if (m.HasProperty("_UnderlayOffsetX")) m.SetFloat("_UnderlayOffsetX", 0f);
            if (m.HasProperty("_UnderlayOffsetY")) m.SetFloat("_UnderlayOffsetY", 0f);
            if (m.HasProperty("_UnderlayDilate")) m.SetFloat("_UnderlayDilate", 1f);
            if (m.HasProperty("_UnderlaySoftness")) m.SetFloat("_UnderlaySoftness", 0.15f);
        }
        m.renderQueue = 3300;
        AssetDatabase.CreateAsset(m, path);
        return AssetDatabase.LoadAssetAtPath<Material>(path);
    }

    // 「显示我的位置」开关的 UI 材质：RA/SwitchUI（无光照 + alpha 裁切 + _Color 染色）
    private static Material MakeSwitchMat(string name, string texAssetPath, Color tint, int layer)
    {
        EnsureFolder(MatDir);
        string path = MatDir + "/" + name + ".mat";
        AssetDatabase.DeleteAsset(path);
        var sh = Shader.Find("RA/SwitchUI");
        if (sh == null)
        {
            Debug.LogError("[RA] 找不到着色器 RA/SwitchUI（检查 Assets/RealityAnchor/Shaders/RA_SwitchUI.shader）");
            sh = Shader.Find("Unlit/Transparent Cutout");
        }
        var m = new Material(sh);
        m.name = name;
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texAssetPath);
        if (tex == null) Debug.LogError("[RA] 找不到开关贴图 " + texAssetPath);
        if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", tex);
        m.mainTexture = tex;
        if (m.HasProperty("_Color")) m.SetColor("_Color", tint);
        if (m.HasProperty("_Cutoff")) m.SetFloat("_Cutoff", 0.5f);
        m.renderQueue = 2400 + layer;
        AssetDatabase.CreateAsset(m, path);
        return AssetDatabase.LoadAssetAtPath<Material>(path);
    }

    // 用 Unlit/Color：场景里没有灯，Standard 材质会被渲染成接近纯黑
    private static Material MakeMat(string name, Color c, float emission)
    {
        EnsureFolder(MatDir);
        string path = MatDir + "/" + name + ".mat";
        AssetDatabase.DeleteAsset(path);
        var sh = Shader.Find("Unlit/Color");
        if (sh == null) sh = Shader.Find("Standard");
        var m = new Material(sh);
        m.name = name;
        m.color = c;
        if (m.HasProperty("_Color")) m.SetColor("_Color", c);
        if (emission > 0f && m.HasProperty("_EmissionColor"))
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", c * emission);
        }
        AssetDatabase.CreateAsset(m, path);
        return AssetDatabase.LoadAssetAtPath<Material>(path);
    }

    private static GameObject MakeCube(Transform parent, string name, Vector3 localPos, Vector3 scale, Material mat)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localRotation = Quaternion.identity;
        go.transform.localScale = scale;
        var mr = go.GetComponent<MeshRenderer>();
        if (mr != null && mat != null) mr.sharedMaterial = mat;
        if (mr != null) mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return go;
    }

    // 圆点：用圆柱片（默认高 2、直径 1），转 90° 让它正面朝 +Z，去掉碰撞体
    private static GameObject MakeDisc(Transform parent, string name, Vector3 localPos, float diameter, float thickness, Material mat)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        go.transform.localScale = new Vector3(diameter, thickness * 0.5f, diameter);
        var mr = go.GetComponent<MeshRenderer>();
        if (mr != null && mat != null) mr.sharedMaterial = mat;
        if (mr != null) mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        var col = go.GetComponent<Collider>();
        if (col != null) Object.DestroyImmediate(col);
        return go;
    }

    // 单面平面：给需要"贴图原样显示"的地方用（Cube 的背面是镜像的）
    private static GameObject MakeQuad(Transform parent, string name, Vector3 localPos, Vector2 size, Material mat)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        // Quad 默认正面朝 +z；面板整体转了 180°，所以要再转半圈让正面朝玩家
        go.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
        go.transform.localScale = new Vector3(size.x, size.y, 1f);
        var mr = go.GetComponent<MeshRenderer>();
        if (mr != null && mat != null) mr.sharedMaterial = mat;
        if (mr != null) mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return go;
    }

    private static TextMeshPro MakeLabel(Transform parent, string name, string text, TMP_FontAsset font,
        Vector3 localPos, float worldW, float worldH, int fontSize, TextAlignmentOptions align, Color color)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);

        var tmp = go.AddComponent<TextMeshPro>();
        if (font != null) tmp.font = font;
        tmp.text = text;
        tmp.fontSize = fontSize;
        tmp.color = color;
        tmp.alignment = align;
        tmp.enableWordWrapping = false;
        tmp.overflowMode = TextOverflowModes.Overflow;
        // 动态拼接的玩家名原样进 TMP，必须关闭富文本解析：否则名字里的 <color>/<size> 标签会破坏整行排版
        tmp.richText = false;
        tmp.raycastTarget = false;

        tmp.rectTransform.sizeDelta = new Vector2(worldW * K, worldH * K);
        // TextMeshPro 用的是 RectTransform，位置要走 anchoredPosition3D，直接改 localPosition 会被锚点重算覆盖
        tmp.rectTransform.anchoredPosition3D = localPos;

        go.transform.localPosition = localPos;
        // TMP 的 3D 文本正面朝 -Z，而面板正面朝 +Z（玩家从出生点方向看过来），
        // 不转 180° 的话玩家看到的是镜像反字。
        go.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
        go.transform.localScale = Vector3.one / K;
        return tmp;
    }
}
