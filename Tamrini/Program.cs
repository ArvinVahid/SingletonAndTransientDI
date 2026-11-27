using Microsoft.Extensions.DependencyInjection;
using System.Runtime.ConstrainedExecution;

namespace Tamrini
{
    internal class Program
    {
        static void Main(string[] args)
        {
            var container = new ManualDependencyInjection();

            container.AddSingleton<IEngine, Engine>();

            container.AddTransient<Car, Car>();

            Console.WriteLine("Services registered");

            var car1 = container.GetRequiredService<Car>();

            var car2 = container.GetRequiredService<Car>();

            Console.WriteLine(
                $"Same car: {ReferenceEquals(car1, car2)}");

            Console.WriteLine(
                $"Same engine ID: {car1.EngineId == car2.EngineId}");
        }
    }

    public sealed class ManualDependencyInjection
    {
        private readonly Dictionary<Type, ServiceDescriptor> _registrations = new();

        private readonly Dictionary<Type, object> _singletonInstances = new();

        public void AddSingleton<TService, TImplementation>()
            where TService : class
            where TImplementation : class, TService
        {
            Register<TService, TImplementation>(ServiceLifetime.Singleton);
        }

        public void AddTransient<TService, TImplementation>()
            where TService : class
            where TImplementation : class, TService
        {
            Register<TService, TImplementation>(ServiceLifetime.Transient);
        }

        private void Register<TService, TImplementation>(ServiceLifetime serviceLifeTime)
        {
            var descriptor = new ServiceDescriptor(typeof(TService), typeof(TImplementation), serviceLifeTime);
            _registrations[descriptor.ServiceType] = descriptor;
        }

        public T GetRequiredService<T>()
        {
            return (T)Resolve(typeof(T));
        }

        private Object Resolve(Type serviceType)
        {
            if (!_registrations.TryGetValue(serviceType, out var descriptor))
            {
                throw new InvalidOperationException($"Service '{serviceType.Name}' is not registered.");
            }

            if (descriptor.Lifetime == ServiceLifetime.Singleton)
            {
                if (_singletonInstances.TryGetValue(descriptor.ServiceType, out var existingInstance))
                {
                    return existingInstance;
                }
            }

            var instance = CreateInstance(descriptor);

            if (descriptor.Lifetime == ServiceLifetime.Singleton)
            {
                _singletonInstances[descriptor.ServiceType] = instance;
            }

            return instance;
        }

        private object CreateInstance(ServiceDescriptor descriptor)
        {
            var constructor = descriptor.ImplementationType.GetConstructors().Single();

            var parameters = constructor.GetParameters();

            var arguments = parameters.Select(parameter => Resolve(parameter.ParameterType)).ToArray();

            return constructor.Invoke(arguments);
        }
    }

    public enum ServiceLifetime
    {
        Singleton,
        Transient
    }

    public sealed class ServiceDescriptor
    {
        public ServiceDescriptor(Type serviceType, Type implementationType, ServiceLifetime lifetime)
        {
            ServiceType = serviceType;
            ImplementationType = implementationType;
            Lifetime = lifetime;
        }

        public Type ServiceType { get; }

        public Type ImplementationType { get; }

        public ServiceLifetime Lifetime { get; }
    }

    public sealed class Engine : IEngine
    {
        public Guid Id { get; } = Guid.NewGuid();

        public Engine()
        {
            Console.WriteLine("Engine constructed");
        }

        public void Start()
        {
            Console.WriteLine("Engine started");
        }
    }

    public sealed class Car
    {
        private readonly IEngine _engine;

        public Guid Id { get; } = Guid.NewGuid();

        public Car(IEngine engine)
        {
            _engine = engine;

            Console.WriteLine("Car constructed");
        }

        public Guid EngineId => _engine.Id;

        public void Drive()
        {
            _engine.Start();
        }
    }

    public interface IEngine
    {
        Guid Id { get; }
        void Start();
    }
}