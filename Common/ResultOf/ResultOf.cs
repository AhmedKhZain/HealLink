using Common.Errors;

namespace Common.ResultOf
{
    public class ResultOf<TValue> : IResultOf<TValue>
    {
        private readonly TValue? _value;
        private readonly DoneStatus _status;
        private readonly List<Error> _errors;

        public bool IsDone => _errors.Count == 0;
        public bool IsFailure => _errors.Count > 0;

        public List<Error> Errors => _errors;

        public TValue Value
        {
            get
            {
                if (IsFailure)
                {
                    throw new InvalidOperationException("Cannot access the value of a failed result.");
                }
                return _value!;
            }
        }

        private ResultOf(Error error)
        {
            _errors = [error];
        }

        private ResultOf(List<Error> errors)
        {
            _errors = errors;
        }

        private ResultOf(TValue value, DoneStatus status)
        {
            _value = value;
            _status = status;
            _errors = [];
        }

        public static ResultOf<TValue> FromValue(TValue value, DoneStatus status = DoneStatus.Done)
            => new(value, status);

        public static ResultOf<TValue> FromError(Error error)
            => new(error);

        public static ResultOf<TValue> FromErrors(List<Error> errors)
            => new(errors);

        public static implicit operator ResultOf<TValue>(TValue value)
            => new(value, DoneStatus.Done);

        public static implicit operator ResultOf<TValue>(Error error)
            => new(error);

        public static implicit operator ResultOf<TValue>(List<Error> errors)
            => new(errors);

        public TNextValue Match<TNextValue>(
            Func<TValue, DoneStatus, TNextValue> onValue,
            Func<List<Error>, TNextValue> onError)
            => IsFailure ? onError(_errors) : onValue(_value!, _status);

        public TNextValue Match<TNextValue>(
            Func<TValue, TNextValue> onValue,
            Func<List<Error>, TNextValue> onError)
            => IsFailure ? onError(_errors) : onValue(_value!);

        public static IResultOf<TValue> Success(object cachedValue)
            => new ResultOf<TValue>((TValue)cachedValue, DoneStatus.Done);

        public static IResultOf<TValue> Cached(TValue cachedValue)
            => new ResultOf<TValue>(cachedValue, DoneStatus.Cached);
    }
}
