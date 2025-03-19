using Picky8.Models;
using System;
using System.Text;
using static Picky8.Constants;


namespace Picky8
{
    public class SetToolStateCommand : MessageRelayCommand
    /*------------------------------------------------------------------------------
    * 
    *-------------------------------------------------------------------------------*/
    {
        public MachineMessage msg;
        PickToolModel.TipStates state;
        PickToolModel tool;


        public SetToolStateCommand(PickToolModel _tool, PickToolModel.TipStates _state )
        {
            msg = new MachineMessage();
            msg.messageCommand = this;
            tool = _tool;
            state = _state;
            msg.cmd = Encoding.ASCII.GetBytes("J102 Set Tool State Command");
        }

        public MachineMessage GetMessage()
        {
            return msg;
        }

        public bool PreMessageCommand(MachineMessage msg)
        {
            return true;
        }

        public bool PostMessageCommand(MachineMessage msg)
        {
            tool.State = state;
            return true;
        }
    }
}
