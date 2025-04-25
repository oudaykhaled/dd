using DigitalDefender.Application.Services;

namespace DigitalDefender.Test
{
    internal class Program
    {
        static void Main(string[] args)
        {
            PasswordService passwordService = new PasswordService();
            string password = passwordService.CreateHash("Wat3rSt!ne@free");
            password = passwordService.CreateHash("Wat3rSt!ne@admin");
            password = passwordService.CreateHash("test");

            Console.ReadLine();
        }
    }
}
