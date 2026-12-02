namespace Domain.Results;

public abstract class Results
{
    protected Results(bool isSuccess, string message)
    {
        IsSuccess = isSuccess;
        Message = message;
    }
    
    public bool IsSuccess { get; private set; }
    public string Message { get; private set; }
}

public class ResultsData<T> : Results
{
    public ResultsData(T? data, bool isSuccess = true, string message = "")
        : base(isSuccess, message)
    {
        Data = data;
    }
    
    public T? Data { get; set; }

    public static ResultsData<T> Success(T data) => new(data);
    
    public static ResultsData<T> Error(string message) => new(default, false, message);
}