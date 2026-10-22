using HG;

namespace VFiX
{
    internal sealed class CoroutineResult<T>
    {
        public static readonly CoroutineResultPool pool = new CoroutineResultPool();

        public T Value;

        public sealed class CoroutineResultPool : BasePool<CoroutineResult<T>>
        {
            public override void ResetItem(CoroutineResult<T> item)
            {
                item.Value = default;
            }
        }
    }
}
