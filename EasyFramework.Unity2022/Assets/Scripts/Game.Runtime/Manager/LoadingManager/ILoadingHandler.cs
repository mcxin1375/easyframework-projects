namespace Game.Data
{
    public interface ILoadingHandler
    {
        bool IsLoading { get; }
        float Progress => 0;
        int Weight => 100;
    }
}
