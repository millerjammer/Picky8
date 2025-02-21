using System;
using System.Windows.Input;

namespace Picky8
{
    internal class RelayCommand : ICommand
    {
        private readonly Action<object> _executeWithParam;
        private readonly Action _execute;
        private readonly Predicate<object> _canExecute;

        public RelayCommand(Action execute)
        {
            _execute = execute;
        }

        public RelayCommand(Action<object> executeWithParam)
        {
            _executeWithParam = executeWithParam;
        }

        public RelayCommand(Action<object> executeWithParam, Predicate<object> canExecute)
        {
            _executeWithParam = executeWithParam;
            _canExecute = canExecute;
        }

        public bool CanExecute(object parameter)
        {
            return _canExecute?.Invoke(parameter) ?? true;
        }

        public void Execute(object parameter)
        {
            if (_execute != null)
                _execute();
            else
                _executeWithParam(parameter);
        }

        public event EventHandler CanExecuteChanged;
    }

}
