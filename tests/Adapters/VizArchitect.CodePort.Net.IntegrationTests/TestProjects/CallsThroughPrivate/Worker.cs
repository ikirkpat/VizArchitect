namespace Hidden
{
  public class Target
  {
    public void Done()
    {
    }
  }

  public class Worker
  {
    public void Start()
    {
      Step();
    }

    public void Loop()
    {
      Ping();
    }

    private void Step()
    {
      new Target().Done();
    }

    private void Ping()
    {
      Pong();
    }

    private void Pong()
    {
      Ping();
      new Target().Done();
    }
  }
}
