using Microsoft.Extensions.DependencyInjection;
using System.Runtime.ConstrainedExecution;

namespace Tamrini
{
    internal class Program
    {
        static void Main(string[] args)
        {
            var container = new ManualDependencyInjection();

            container.AddSingleton<Engine, Engine>();

            container.AddSingleton<Car, Car>();

            var car1 = container.GetRequiredService<Car>();

            var car2 = container.GetRequiredService<Car>();

            Console.WriteLine(ReferenceEquals(car1, car2));
        }
    }

    public class ManualDependencyInjection
    {
        private readonly Dictionary<Type, Type> _registrations = new();

        private readonly Dictionary<Type, object> _instances = new();

        public void AddSingleton<TService, TImplementation>()
            where TService : class
            where TImplementation : class, TService
        {
            _registrations[typeof(TService)] = typeof(TImplementation);
        }

        public T GetRequiredService<T>()
        {
            return (T)Resolve(typeof(T));
        }

        private Object Resolve(Type serviceType)
        {
            if (_instances.TryGetValue(serviceType, out var existing))
            {
                return existing;
            }

            var implementationType = _registrations[serviceType];

            var constructor = implementationType.GetConstructors().Single();
            var parameters = constructor.GetParameters();
            var arguments = parameters.Select(p => Resolve(p.ParameterType)).ToArray();
            var instance = constructor.Invoke(arguments);

            _instances[serviceType] = instance;

            return instance;
        }
    }

    public class Engine
    {
        public Engine()
        {
            Console.WriteLine("Engine Created");
        }
    }

    public class Car
    {
        private readonly Engine _engine;

        public Car(Engine engine)
        {
            _engine = engine;
            Console.WriteLine("Car Created");
        }
    }
}
