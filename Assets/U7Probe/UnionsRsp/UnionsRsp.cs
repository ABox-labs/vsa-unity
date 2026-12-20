namespace U7Probe.UnionsRsp
{
    public record Cat(string Name);
    public record Dog(string Name);
    public union Pet(Cat, Dog);

    public static class Probe
    {
        public static string Run()
        {
            Pet pet = new Dog("rex");
            var text = pet switch { Cat c => "cat " + c.Name, Dog d => "dog " + d.Name };
            return "union " + text + " lang=" + typeof(Probe).Assembly.GetName().Name;
        }
    }
}
