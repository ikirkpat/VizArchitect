using System;

namespace Shapes
{
  public class Circle
  {
    public const double Pi = 3.14;

    public Circle(double radius)
    {
      Radius = radius;
    }

    public double Radius { get; }

    public event EventHandler? Changed;

    public double this[int index] => Radius * index;

    public double Area() => Pi * Radius * Radius;

    public static Circle operator +(Circle left, Circle right) => new Circle(left.Radius + right.Radius);

    internal void Hidden()
    {
      Changed?.Invoke(this, EventArgs.Empty);
    }

    private void AlsoHidden()
    {
    }
  }

  public abstract class Shape
  {
  }

  public struct Point
  {
    public int X;
  }

  public interface IDrawable
  {
    void Draw();
  }

  public record Label(string Text);

  public enum Color
  {
    Red,
    Blue,
  }

  public delegate void Drawn(Shape shape);

  internal class Internal
  {
    public void NotShown()
    {
    }
  }
}
