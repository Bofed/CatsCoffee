namespace CatsCoffee.Dtos;

public class CreateCatPostRequest
{
    public string Title { get; set; } = "";
    public string Text { get; set; } = "";
}

public class CreateCatPostCommentRequest
{
    public string Text { get; set; } = "";
}