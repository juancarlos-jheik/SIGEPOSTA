using System;
using System.Collections.Generic;
using System.Linq;
using SIGEPOSTA.Negocio;
using SIGEPOSTA.Seguridad;

namespace SIGEPOSTA.Datos
{
    /// <summary>
    /// Datos de demostración (ficticios, con fines académicos). Se crean desde C# porque el DNI debe
    /// cifrarse con la llave de esta instalación. Solo se ejecutan si la base está vacía.
    /// </summary>
    public static class Semilla
    {
        public static bool HayDatos()
        {
            return Convert.ToInt32(Db.Escalar("SELECT COUNT(*) FROM Usuario")) > 0;
        }

        /// <summary>Devuelve un mensaje de advertencia (o null).</summary>
        public static string Preparar()
        {
            if (HayDatos())
            {
                if (ServicioCifrado.LlaveRecienCreada)
                    return "La base de datos ya contiene información cifrada con OTRA llave y esta PC no la tiene.\n\n" +
                           "Importe la llave exportada desde la PC principal (menú Seguridad > Importar llave) " +
                           "antes de trabajar; de lo contrario los DNI y diagnósticos no podrán leerse.";
                return null;
            }
            Ejecutar();
            return null;
        }

        private static Posta Buscar(List<Posta> postas, string fragmento)
        {
            return postas.First(p => p.Nombre.Contains(fragmento));
        }

        private static PersonalSalud NuevoPersonal(CargoPersonal cargo, string dni, string nombres, string apellidos, string sexo,
                                                   int edad, string tel, string cod, string esp, Posta posta)
        {
            PersonalSalud p = PersonalSalud.Crear(cargo);
            p.Dni = dni; p.Nombres = nombres; p.Apellidos = apellidos; p.Sexo = sexo;
            p.FechaNacimiento = DateTime.Today.AddYears(-edad).AddDays(-40);
            p.Telefono = tel; p.CodigoColegiatura = cod; p.EspecialidadOArea = esp; p.IdPosta = posta.IdPosta;
            RepoPersonal.Insertar(p);
            return p;
        }

        private static Paciente NuevoPaciente(string dni, string nombres, string apellidos, string sexo, int edadAnios, int edadDias,
                                              string tel, string dir, Posta posta, bool sis, bool gestante)
        {
            Paciente p = new Paciente();
            p.Dni = dni; p.Nombres = nombres; p.Apellidos = apellidos; p.Sexo = sexo;
            p.FechaNacimiento = DateTime.Today.AddYears(-edadAnios).AddDays(-edadDias);
            p.Telefono = tel; p.Direccion = dir; p.IdPostaAsignada = posta.IdPosta; p.TieneSIS = sis; p.Gestante = gestante;
            RepoPacientes.Insertar(p);
            return p;
        }

        private static Cita NuevaCita(Paciente pac, PersonalSalud prof, Posta posta, DateTime fecha, int h, int m, string consultorio, string motivo)
        {
            Cita c = new Cita();
            c.Paciente = pac; c.Medico = prof; c.IdPosta = posta.IdPosta; c.Fecha = fecha.Date; c.Hora = new TimeSpan(h, m, 0);
            c.Consultorio = consultorio; c.Motivo = motivo; c.Prioridad = pac.CalcularPrioridad();
            RepoCitas.Programar(c);
            return c;
        }

        public static void Ejecutar()
        {
            List<Posta> postas = RepoPostas.Listar(false);
            Posta sjb = Buscar(postas, "San Juan Bautista");
            Posta carmen = Buscar(postas, "Carmen Alto");
            Posta aac = Buscar(postas, "Cáceres");

            // Personal (posta San Juan Bautista = caso de estudio del documento de casos de uso)
            PersonalSalud medico = NuevoPersonal(CargoPersonal.Medico, "10000001", "Luis Alberto", "Huamaní Quispe", "M", 41, "966111001", "CMP 045821", "Medicina General", sjb);
            PersonalSalud enfermera = NuevoPersonal(CargoPersonal.Enfermero, "10000002", "María Elena", "Ccahuana Palomino", "F", 36, "966111002", "CEP 078412", "Triaje y procedimientos", sjb);
            PersonalSalud obstetra = NuevoPersonal(CargoPersonal.Obstetra, "10000003", "Rosa Milagros", "Pariona Vargas", "F", 33, "966111003", "COP 023145", "Materno Infantil", sjb);
            NuevoPersonal(CargoPersonal.Administrativo, "10000004", "Juan Carlos", "Cárdenas Ayala", "M", 29, "966111004", "", "Admisión", sjb);
            NuevoPersonal(CargoPersonal.Tecnico, "10000005", "Edgar", "Huaccha Ccente", "M", 31, "966111005", "", "Técnico en enfermería", sjb);
            PersonalSalud medico2 = NuevoPersonal(CargoPersonal.Medico, "10000006", "Katherine", "Gutiérrez Huamán", "F", 38, "966111006", "CMP 051093", "Pediatría", carmen);
            NuevoPersonal(CargoPersonal.Enfermero, "10000007", "Wilfredo", "Lizarbe Medina", "M", 34, "966111007", "CEP 081120", "Inmunizaciones", aac);

            // Usuarios (contraseñas de demostración: cámbielas en producción)
            RepoUsuarios.Crear("admin", "admin123", RolUsuario.Administrador, null);
            RepoUsuarios.Crear("admision", "admision123", RolUsuario.Admision, Listado(RepoPersonal.Listar(sjb.IdPosta, true), CargoPersonal.Administrativo));
            RepoUsuarios.Crear("enfermera", "enfermera123", RolUsuario.Enfermera, enfermera.IdPersonal);
            RepoUsuarios.Crear("obstetra", "obstetra123", RolUsuario.Obstetra, obstetra.IdPersonal);
            RepoUsuarios.Crear("medico", "medico123", RolUsuario.Medico, medico.IdPersonal);
            RepoUsuarios.Crear("medico2", "medico123", RolUsuario.Medico, medico2.IdPersonal);

            // Pacientes de ejemplo (variedad de grupos etarios y SIS)
            Paciente nilda = NuevoPaciente("20000001", "Nilda", "Quispe Huamán", "F", 67, 10, "955000001", "Jr. Los Incas 120", sjb, true, false);
            Paciente ronaldo = NuevoPaciente("20000002", "Ronaldo", "Ccallocunto Pérez", "M", 3, 20, "955000002", "Av. Perú 455", sjb, true, false);
            Paciente yesenia = NuevoPaciente("20000003", "Yesenia", "Palomino Gutiérrez", "F", 27, 15, "955000003", "Psje. Las Flores 18", sjb, true, true);
            Paciente wilfredo = NuevoPaciente("20000004", "Wilfredo", "Huaccha Ccente", "M", 41, 5, "955000004", "Jr. Ayacucho 301", sjb, false, false);
            Paciente marleni = NuevoPaciente("20000005", "Marleni", "Vargas Ayala", "F", 14, 30, "955000005", "Urb. Ciudad de Dios B-4", sjb, true, false);
            Paciente hugo = NuevoPaciente("20000006", "Hugo", "Cárdenas Ramos", "M", 73, 40, "955000006", "Jr. Libertad 77", sjb, true, false);
            NuevoPaciente("20000007", "Sonia", "Ccahuana Medina", "F", 35, 12, "955000007", "Carmen Alto s/n", carmen, true, false);
            NuevoPaciente("20000008", "Edwin", "Pariona Lizarbe", "M", 25, 8, "955000008", "AA. Cáceres Mz C", aac, false, false);

            // Citas de hoy (para ver la cola) y de mañana (para probar los recordatorios)
            NuevaCita(nilda, medico, sjb, DateTime.Today, 8, 30, "Consultorio 1", "Control de presión arterial");
            NuevaCita(ronaldo, medico, sjb, DateTime.Today, 9, 0, "Consultorio 1", "Fiebre y tos");
            NuevaCita(yesenia, obstetra, sjb, DateTime.Today, 9, 30, "Obstetricia", "Control prenatal");
            NuevaCita(wilfredo, medico, sjb, DateTime.Today, 10, 0, "Consultorio 1", "Dolor lumbar");
            NuevaCita(marleni, enfermera, sjb, DateTime.Today, 10, 30, "Tópico", "Vacunación");
            NuevaCita(hugo, medico, sjb, DateTime.Today.AddDays(1), 8, 30, "Consultorio 1", "Control de diabetes");
            NuevaCita(nilda, medico, sjb, DateTime.Today.AddDays(1), 9, 0, "Consultorio 1", "Resultados de laboratorio");
        }

        private static int? Listado(List<PersonalSalud> lista, CargoPersonal cargo)
        {
            PersonalSalud p = lista.First(x => x.Cargo == cargo);
            return p.IdPersonal;
        }
    }
}
