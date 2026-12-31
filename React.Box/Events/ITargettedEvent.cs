using React.Core;

namespace React.Box.Events
{
    public interface ITargettedEvent
    {
        bool IsOnPath(ElementPathBuilder path);
    }
}
