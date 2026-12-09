namespace Game.Runtime
{
    public interface ILoadingHandler
    {
        bool IsLoading { get; }
        float Progress => 0;
        int Weight => 100;
    }
}
