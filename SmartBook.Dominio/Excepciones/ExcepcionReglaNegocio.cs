using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SmartBook.Dominio.Excepciones
{
    public class ExcepcionReglaNegocio : Exception
    {
        public ExcepcionReglaNegocio(string mensaje) : base(mensaje)
        {

        }
        public ExcepcionReglaNegocio(string mensaje, Exception interna)
            : base(mensaje, interna)
        {

        }
    }
}