namespace React.Core
{
    public class ElementPath
    {
        private readonly string[] path;

        public ElementPath(string[] path)
        {
            this.path = path;
        }

        public string[] Path => path;

        public bool EndsWith(string segment)
        {
            return Path[Path.Length - 1] == segment;
        }
    }
}
