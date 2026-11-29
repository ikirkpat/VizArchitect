namespace Calls
{
  public class Store
  {
    public int Count;

    public Store()
    {
    }

    public string Name { get; set; } = "";

    public void Save()
    {
    }
  }

  public class Service
  {
    public void Run()
    {
      Store store = new Store();
      store.Save();
      store.Save();
      string name = store.Name;
      int count = store.Count;
    }

    public int Countdown(int value)
    {
      if (value <= 0)
      {
        return 0;
      }

      return Countdown(value - 1);
    }
  }
}
