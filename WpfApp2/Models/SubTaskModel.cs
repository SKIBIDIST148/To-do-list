using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace WpfApp2.Models
{
    public class SubTaskModel
    {
        public Guid Id { get; set; } = Guid.NewGuid();

        public Guid TaskId { get; set; }

        public string Name { get; set; }

        public bool IsCompleted { get; set; }
    }

    public enum PriorityType
    {
        High,
        Medium,
        Low
    }

    public enum TaskStatusType
    {
        New,
        InProgress,
        Completed
    }

}
