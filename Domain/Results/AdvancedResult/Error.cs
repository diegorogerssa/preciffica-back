// namespace Domain.Results;
//
// public class Error : IError
// {
//     public string Code { get; set; }
//     public string Message { get; set; }
//     public string ApplicationName { get; set; }
//     public string ApplicationName { get; set; }
//
//     public Error(string code, string message)
//     {
//         Code = code;
//         Message = message;
//         Layer = ResultContext.Layer;
//         ApplicationName = ResultContext.ApplicationName;
//     }
//     
//     public Error((string code, string message) error)
//     {
//         ValidateCtor(error.code, error.message);
//         Code = error.code;
//         Message = error.message;
//         Layer = ResultContext.Layer;
//         ApplicationName = ResultContext.ApplicationName;
//     }
//
//     public Error()
//     {
//         Layer = ResultContext.Layer;
//         ApplicationName = ResultContext.ApplicationName;
//     }
//
//     private static void ValidateCtor(string code, string message)
//     {
//         if (string.IsNullOrEmpty(code))
//         {
//             throw new ArgumentNullException("code");
//         }
//         if (string.IsNullOrEmpty(message))
//         {
//             throw new ArgumentNullException("code");
//         }
//     }
//     
//     public override string ToString()
//     {
//         if (string.IsNullOrWhiteSpace(ApplicationName))
//         {
//             throw new ArgumentNullException("ApplicationName");
//         }
//
//         if (Layer == LayerEnum.None)
//         {
//             throw new ArgumentNullException("Layer");
//         }
//         return $"[{Layer}] {ApplicationName} - {Code}: {Message}";
//     }
// }