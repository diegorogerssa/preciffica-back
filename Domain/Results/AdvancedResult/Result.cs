// using System.Diagnostics;
// using System.Runtime.InteropServices.JavaScript;
// using System.Text.Json.Serialization;
// using Domain.Results;
//
// namespace Domain.Result;
//
// public class Result
// {
//     private Error _error;
//
//     [JsonIgnore]
//     public Error Error
//     {
//         get
//         {
//             if (IsSuccess)
//             {
//                 throw new InvalidOperationException(ResultMessages.ErrorMessageToSuccess);
//             }
//
//             return _error;
//         }
//         private set
//         {
//             _error = value;
//         }
//     }
//     
//     public bool IsSuccess { get; private set; }
//
//     private Result()
//     {
//     }
//
//     protected Result(bool isSuccess, Error error)
//     {
//         IsSuccess = isSuccess;
//         _error = error;
//     }
//
//     protected Result(string code, string message)
//     {
//         IsSuccess = false;
//         _error = new Error(code, message);
//     }
//
//     protected Result((string code, string message) error)
//     {
//         IsSuccess = false;
//         _error = new Error(error.code, error.message);
//     }
//
//     [DebuggerStepThrough]
//     public static Result Ok()
//     {
//         return new Result(isSuccess: true, null);
//     }
//     
//     [DebuggerStepThrough]
//     public static Result Fail(string code, string message)
//     {
//         return new Result(code, message);
//     }
//     
//     [DebuggerStepThrough]
//     public static Result Fail((string, string) item)
//     {
//         return Fail(item.ToTuple());
//     }
//     
//     [DebuggerStepThrough]
//     public static Result Fail(Tuple<string, string> item)
//     {
//         return Fail(item.Item1, item.Item2);
//     }
//     
//     [DebuggerStepThrough]
//     public static Result Fail(Error error)
//     {
//         return Fail(isSuccess: false, error);
//     }
//     
//     [DebuggerStepThrough]
//     public static Result<T> Ok<T>(T value)
//     {
//         return new Result<T>(isSuccess: true, null, value);
//     }
//     
//     [DebuggerStepThrough]
//     public static Result<T> Fail<T>(string code, string message)
//     {
//         return new Result<T>(isSuccess: false, new Error(code, message), default(T));
//     }
//     
//     [DebuggerStepThrough]
//     public static Result<T> Fail<T>((string , string) item)
//     {
//         return new Fail<T>(item.ToTuple());
//     }
//     
//     [DebuggerStepThrough]
//     public static Result<T> Fail<T>(Tuple<string, string> item)
//     {
//         return new Result<T>(isSuccess: false, new Error(item.Item1, item.Item2), default(T));
//     }
//     
//     [DebuggerStepThrough]
//     public static Result<T> Fail<T>(Error error)
//     {
//         return Result<T>(isSuccess: false, error, default<T>);
//     }
//     
//     [DebuggerStepThrough]
//     public static Result<TValue, TError> Ok<TValue, TError>(TValue,  TError) where TError : IError
//     {
//         return new Result<TValue, TError>(isSuccess: true, default(TError), TValue);
//     }
//     
//     [DebuggerStepThrough]
//     public static Result<TValue, TError> Fail<TValue, TError>(TValue,  TError) where TError : IError
//     {
//         return new Result<TValue, TError>(isSuccess: false, default(TError), TValue);
//     }
// }