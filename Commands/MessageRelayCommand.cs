namespace Picky8
{
    public interface MessageRelayCommand
    {
        bool PreMessageCommand(MachineMessage msg);
        bool PostMessageCommand(MachineMessage msg);
    }
}
