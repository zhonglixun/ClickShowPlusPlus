using System.Windows.Media;

namespace ClickShow.Entities
{
    public sealed class ProcessEntry
    {
        public ProcessEntry(string name, ImageSource icon)
        {
            Name = name;
            Icon = icon;
        }

        public string Name { get; }

        public ImageSource Icon { get; }
    }
}
