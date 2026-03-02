namespace MySimpleTestFramework
{
    public interface ISharedContext
    {
        void Init();
        void Cleanup();
    }

    public interface IUseSharedContext<T> where T : ISharedContext, new()
    {
        void SetContext(T context);
    }
}