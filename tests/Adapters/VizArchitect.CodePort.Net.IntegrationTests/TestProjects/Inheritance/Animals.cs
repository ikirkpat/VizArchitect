namespace Animals
{
  public interface ILiving
  {
  }

  public interface IAnimal : ILiving
  {
  }

  public interface IPet
  {
  }

  public abstract class Animal
  {
  }

  public class Dog : Animal, IAnimal, IPet
  {
  }

  public struct Tag : IPet
  {
  }
}
