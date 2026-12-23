using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Collections.ObjectModel;

namespace WpfApp2.Models
{
    public class TaskModel
    {
        public Guid Id { get; set; } = Guid.NewGuid();

        public string Title { get; set; }

        public string Description { get; set; } = string.Empty;

        public DateTime Deadline { get; set; }

        public PriorityType Priority { get; set; }

        public TaskStatusType Status { get; set; }

        public Guid ProjectId { get; set; }

        public ObservableCollection<SubTaskModel> SubTasks { get; set; }
            = new ObservableCollection<SubTaskModel>();

        public bool IsExpired =>
            Deadline < DateTime.Now &&
            Status != TaskStatusType.Completed;
    }
}
