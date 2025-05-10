using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Marking.Interfaces
{
    public interface IMarkingService
    {
        Task<string> SubmitProductRequestAsync(object productPayload);
    }
}
