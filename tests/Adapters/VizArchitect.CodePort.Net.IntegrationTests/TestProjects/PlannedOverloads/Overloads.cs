using System.Collections.Generic;
using System.Threading;

namespace Shapes
{
  public class Order
  {
  }

  public class Overloads
  {
    public Overloads(int seed)
    {
    }

    public int this[string key] => 0;

    public static Overloads operator +(Overloads left, Overloads right) => left;

    public static Overloads operator -(Overloads value) => value;

    public static implicit operator Overloads(int value) => new Overloads(value);

    public void Pay(Order order)
    {
    }

    public void Pay(List<int> ids)
    {
    }

    public void Pay(int[] amounts)
    {
    }

    public void Pay(int? amount)
    {
    }

    public void Pay(string? note)
    {
    }

    public void Pay(Dictionary<string, List<int>> amounts)
    {
    }

    public void Fill(ref int count)
    {
    }

    public bool TryGet(out string value)
    {
      value = string.Empty;
      return true;
    }

    public void Read(in decimal amount)
    {
    }

    public void Log(params string[] lines)
    {
    }

    public void Wait(CancellationToken token)
    {
    }

    public T Echo<T>(T item) => item;
  }

  public class Box<T>
  {
    public void Put(T item)
    {
    }
  }
}
