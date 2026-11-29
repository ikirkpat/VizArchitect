namespace Packages
{
  public class Writer
  {
    public string Write(object value)
    {
      string text = Newtonsoft.Json.JsonConvert.SerializeObject(value);
      System.Console.WriteLine(text);
      return text;
    }
  }
}
