using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Flows;

public interface INotifier
{
  void Send(string text);
}

public class Stock
{
  public string Label { get; set; } = string.Empty;

  public int Total
  {
    get { return Count("all"); }
  }

  public int Count(string sku) => sku.Length;

  public bool Has(string sku)
  {
    return Count(sku) > 0;
  }

  public void Reserve(string sku)
  {
  }

  public static Stock operator +(Stock left, Stock right)
  {
    left.Reserve("merge");
    return left;
  }
}

public class Orders
{
  private readonly Stock stock;
  private readonly INotifier notifier;

  public Orders(Stock stock, INotifier notifier)
  {
    this.stock = stock;
    this.notifier = notifier;
    stock.Reserve("new");
  }

  public void Place(string sku)
  {
    stock.Has(sku);
    stock.Reserve(sku);
    stock.Has(sku);
  }

  public void Grade(int size)
  {
    if (size > 10)
    {
      stock.Reserve("big");
    }
    else if (size > 5)
    {
      stock.Has("medium");
    }
    else
    {
      stock.Count("small");
    }
  }

  public void Choose(int size)
  {
    switch (size)
    {
      case 1:
        stock.Reserve("one");
        break;
      default:
        stock.Has("many");
        break;
    }
  }

  public int Size(int size) => size switch
  {
    1 => stock.Count("one"),
    _ => 0,
  };

  public int Pick(bool urgent) => urgent ? stock.Count("now") : 0;

  public int? Safe(Stock? other) => other?.Count("safe");

  public string Fallback(string? name) => name ?? stock.Label;

  public bool Both(bool first) => first && stock.Has("both");

  public void Repeat(List<string> skus)
  {
    for (int index = 0; index < 3; index++)
    {
      stock.Reserve("for");
    }

    foreach (string sku in skus)
    {
      stock.Reserve(sku);
    }

    while (stock.Has("while"))
    {
      stock.Reserve("while");
    }

    do
    {
      stock.Reserve("do");
    }
    while (stock.Has("do"));
  }

  public void Guard()
  {
    try
    {
      stock.Reserve("try");
    }
    catch (IOException)
    {
      stock.Has("io");
    }
    catch (Exception error)
    {
      notifier.Send(error.Message);
    }
    finally
    {
      stock.Count("finally");
    }
  }

  public int Leave(List<string> skus)
  {
    foreach (string sku in skus)
    {
      if (sku.Length == 0)
      {
        break;
      }
    }

    if (skus.Count == 0)
    {
      throw new ArgumentException("empty");
    }

    return stock.Count("leave");
  }

  public void Run()
  {
    First();
    stock.Count("run");
  }

  public IEnumerable<string> Shape(List<string> skus)
  {
    IEnumerable<string> kept = skus.Where(sku => stock.Has(sku));
    Measure("local");
    IEnumerable<string> picked = from sku in kept where stock.Has(sku) select sku;
    return picked;

    int Measure(string sku)
    {
      return stock.Count(sku);
    }
  }

  private void First()
  {
    stock.Reserve("first");
    Second(3);
  }

  private void Second(int depth)
  {
    stock.Has("second");
    if (depth > 0)
    {
      Second(depth - 1);
    }
  }
}
