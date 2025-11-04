using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace UIP_EConsent_API.Mapping
{
    public class ValueWrapper<T>
    {
        public List<T> Value { get; set; } = new List<T>();
    }
}