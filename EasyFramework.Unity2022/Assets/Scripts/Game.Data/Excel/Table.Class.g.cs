using Newtonsoft.Json;
namespace Game.Data
{
    public partial class Level
    {
        public readonly int Id; // Key
        public readonly string Name; // 关卡名
        public readonly EGameMode Mode; // 游戏模式
        public readonly int Order; // 排序
        public readonly string SceneName; // 场景名
        public readonly string BgImage; // 背景图
        public readonly float TimeLimit; // 时限
        public readonly bool IsOpen; // 是否开放
        [JsonConstructor]
        public Level(int Id, string Name, EGameMode Mode, int Order, string SceneName, string BgImage, float TimeLimit, bool IsOpen)
        {
            this.Id = Id;
            this.Name = Name;
            this.Mode = Mode;
            this.Order = Order;
            this.SceneName = SceneName;
            this.BgImage = BgImage;
            this.TimeLimit = TimeLimit;
            this.IsOpen = IsOpen;
        }
    }
    public partial class Template
    {
        public readonly int Id; // id
        public readonly string Value1; // 字符串
        public readonly bool Value2; // 布尔值
        public readonly byte Value3; // 整形
        public readonly short Value4; // 整形
        public readonly ushort Value5; // 整形
        public readonly int Value6; // 整形
        public readonly uint Value7; // 整形
        public readonly long Value8; // 整形
        public readonly ulong Value9; // 整形
        public readonly float Value10; // 浮点
        public readonly double Value11; // 浮点
        public readonly ETestType Value12; // 枚举
        [JsonConstructor]
        public Template(int Id, string Value1, bool Value2, byte Value3, short Value4, ushort Value5, int Value6, uint Value7, long Value8, ulong Value9, float Value10, double Value11, ETestType Value12)
        {
            this.Id = Id;
            this.Value1 = Value1;
            this.Value2 = Value2;
            this.Value3 = Value3;
            this.Value4 = Value4;
            this.Value5 = Value5;
            this.Value6 = Value6;
            this.Value7 = Value7;
            this.Value8 = Value8;
            this.Value9 = Value9;
            this.Value10 = Value10;
            this.Value11 = Value11;
            this.Value12 = Value12;
        }
    }
}
