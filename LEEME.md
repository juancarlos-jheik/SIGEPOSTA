# SIGEPOSTA — Sistema Integral de Gestión para las Postas de Salud del Ayacucho Urbano

Aplicación de escritorio **C# / Windows Forms / ADO.NET** (POO, EIS24-014, Sustentación SP1).
Caso: Red de Postas de Salud de Ayacucho (PS. 24 de Junio – M.R. San Juan Bautista, Carmen Alto,
Andrés Avelino Cáceres, Jesús Nazareno, San Sebastián). Datos ficticios con fines académicos.

---------------------------------------------------------------------------
## 1. Requisitos (en la PC donde se ejecuta)

| Requisito | Detalle |
|---|---|
| Windows 10 / 11 | Ya trae **.NET Framework 4.8** (no hay que instalarlo) |
| **SQL Server** | Cualquiera de estas opciones (basta una): |
|  | • **LocalDB** → se instala con Visual Studio (carga de trabajo "Desarrollo de escritorio .NET") o por separado |
|  | • **SQL Server Express** (gratis, microsoft.com/sql-server/sql-server-downloads) |
|  | • Un servidor SQL de la red/instituto |

No hace falta crear la base de datos ni ejecutar scripts: **la aplicación crea la base `SIGEPOSTA`,
las tablas, los procedimientos almacenados y los datos de ejemplo sola la primera vez.**
(El script equivalente está en `Database/SIGEPOSTA.sql` por si el docente pide verlo o ejecutarlo en SSMS.)

---------------------------------------------------------------------------
## 2. Cómo ejecutarlo (elija una forma)

### A) Más rápido: doble clic en `COMPILAR_Y_EJECUTAR.bat`
Compila con el compilador de C# que ya trae Windows y abre la aplicación. No requiere Visual Studio.

### B) Visual Studio 2019 / 2022
1. Abra `SIGEPOSTA.sln`.
2. Pulse **F5** (Iniciar).

### C) Ejecutable ya compilado: `bin\SIGEPOSTA.exe`
Doble clic. (Generado con el compilador Mono; si no abriera, use la opción A, que compila con el de Microsoft.)

---------------------------------------------------------------------------
## 3. Primera ejecución
1. Aparece el inicio de sesión y abajo "Preparando la base de datos…" (10–30 s la primera vez; la ventana no se congela).
2. Si usa **SQL Server Express** o un servidor: botón **"Configurar conexión…"** → elija la plantilla
   (`.\SQLEXPRESS`, `localhost`, etc.) → **Probar conexión** → **Guardar**.
3. Ingrese con un usuario de la tabla siguiente.

### Usuarios de demostración
| Usuario | Contraseña | Rol (según el documento de casos de uso) | Qué puede hacer |
|---|---|---|---|
| `admin` | `admin123` | Administrador de la red | Postas, personal, usuarios, inventario, reportes, **respaldo y llaves**. No ve diagnósticos (RB-002). |
| `admision` | `admision123` | Personal de Admisión | Registrar pacientes, programar citas, registrar llegada/emergencia. No ve datos clínicos. |
| `enfermera` | `enfermera123` | Enfermera (triaje) | Todo lo anterior + atender + inventario. |
| `obstetra` | `obstetra123` | Obstetra | Igual que enfermera (materno-infantil). |
| `medico` | `medico123` | Médico | Cola, atención, historia clínica, diagnóstico CIE-10, receta. |

> Cambie las contraseñas en uso real (Archivo ▸ Cambiar mi contraseña).

---------------------------------------------------------------------------
## 4. Recorrido sugerido para la sustentación (5 minutos)
1. **admision** → *Pacientes*: escriba el DNI `20000001` → el sistema carga la historia existente (**no duplica historias**).
   Registre un paciente nuevo → recibe su N° de historia `HC-0000xx`.
2. **admision** → *Cola de atención*: seleccione una cita de hoy → **Registrar llegada** (triaje). Pruebe **Emergencia** (DNI `20000004`).
   Observe que la cola se reordena sola (emergencia → prioritarios → hora de llegada) y **la ventana no se congela** (BackgroundWorker).
3. **medico** → *Cola* → **Atender**: elija un CIE-10, escriba tratamiento, agregue un medicamento y **Guardar**.
   Se ejecuta **una sola transacción**: cita atendida + atención + descuento de stock + movimiento de inventario.
   Pruebe recetar más de lo que hay en stock → *Rollback* y no queda nada a medias.
4. **medico** → *Pacientes* → **Ver historia clínica** → diagnósticos descifrados solo para personal autorizado.
5. **admin** → *Inventario*: alertas de stock bajo / por vencer / vencido (datos de demostración en la posta San Juan Bautista).
6. **admin** → *Respaldo y seguridad*: **Generar respaldo** (XML → GZip → AES, en un `Thread`), **Abrir/verificar**,
   **Ver DNI cifrado en la BD** (evidencia de Unidad 4) y **Ver auditoría de accesos**.
7. *Reportes*: pacientes atendidos por posta, stock crítico (procedimientos almacenados), citas del día → CSV o `.xml.gz`.

---------------------------------------------------------------------------
## 5. Dónde está cada unidad del sílabo (evidencia para el docente)

| Unidad | Qué se implementó | Archivos |
|---|---|---|
| **U1 POO** | `Persona` (abstracta) → `Paciente`, `PersonalSalud` (abstracta) → `Medico`, `Enfermero`, `Obstetra`, `TecnicoSalud`, `PersonalAdmision`; polimorfismo en `MostrarDatos()` y `Atender()`; constructores por defecto y parametrizado; `Cita.Reprogramar()` con 3 sobrecargas; encapsulamiento con validación en el `set` (DNI de 8 dígitos) | `Negocio/Persona.cs`, `Paciente.cs`, `PersonalSalud.cs`, `Cita.cs` |
| **U2 Colecciones** | `List<Paciente>`, `List<Cita>`, `Dictionary<int, List<Medicamento>>`; `ColaAtencion : IEnumerable<Cita>` con enumerador propio (`yield return`) y `ObtenerColaAtencion()`; búsquedas, filtros y orden con LINQ | `Negocio/ColaAtencion.cs`, `ContextoMemoria.cs` |
| **U3 Datos** | Serialización **XML** (`XmlSerializer`) + **GZipStream**; respaldo `.sigebak` y reportes `.xml.gz` | `Respaldo/ServicioRespaldo.cs` |
| **U4 Seguridad** | `CryptoStream` + **AES-256** con HMAC-SHA256, PBKDF2 (contraseñas), almacenamiento aislado (`IsolatedStorage`) para la llave y la configuración | `Seguridad/ServicioCifrado.cs`, `AlmacenAislado.cs` |
| **U5 Gestión .NET** | `BackgroundWorker` (cola y recordatorios, con progreso) y `Thread` (respaldo masivo) | `Presentacion/UcCola.cs`, `UcRespaldo.cs`, `FrmLogin.cs` |
| **U6 ADO.NET** | `SqlConnection`, `SqlCommand` parametrizado, `SqlDataReader`, `SqlDataAdapter`, procedimientos almacenados, **transacción** de la atención | `Datos/*.cs` (clave: `RepoCitas.RegistrarAtencion`) |

Arquitectura en capas: `Presentacion` → `Negocio` → `Seguridad` / `Respaldo` → `Datos` → SQL Server.

### Datos tomados de los documentos Word (casos de uso RUP y problema)
- Posta del caso: **PS. 24 de Junio – M.R. San Juan Bautista**; actores: Paciente, Admisión, Enfermera, Obstetra, Médico, SIS.
- **BUC-001** (atención integral con hora de ingreso y egreso), **BUC-003** (emergencia), **BUC-004** (materno-infantil), flujos alternos *Alt-3a* (emergencia) y *Alt-5a* (derivación).
- **RB-001**: todo diagnóstico usa **CIE-10** (se valida el código). **RB-002**: confidencialidad por rol + auditoría de accesos.
- **FUA** para pacientes SIS, grupos etarios (niño, adolescente, adulto, adulto mayor) y copias de respaldo (problema de pérdida de historiales en papel).

### Decisiones de diseño para explicar
- **AES en lugar de DES**: el enunciado ejemplifica DES, pero DES (56 bits) ya no es seguro; el mecanismo (`SymmetricAlgorithm` + `CryptoStream`) es el mismo.
- **DNI cifrado + `DniHash` (HMAC)**: permite impedir historias duplicadas sin guardar el DNI en claro.
- **Llave compartida**: para que varias PC de la red lean los mismos datos, exporte la llave en *Respaldo y seguridad ▸ Exportar llave* e impórtela en las demás PC. **Si se pierde la llave, los datos cifrados no se pueden recuperar**: guarde su copia.
- Los recordatorios de cita están **simulados** (no se conecta a un servicio de SMS real).

---------------------------------------------------------------------------
## 6. Solución de problemas
| Mensaje | Qué hacer |
|---|---|
| "A network-related or instance-specific error…" / no conecta | Instale LocalDB o SQL Express; en *Configurar conexión* use `.\SQLEXPRESS` y pulse **Probar conexión**. |
| "LocalDB is not supported on this platform" | Solo funciona en Windows. |
| La BD quedó a medias | En SQL Server elimine la base `SIGEPOSTA` y vuelva a abrir la aplicación. |
| "La base contiene información cifrada con OTRA llave" | Importe la llave desde la PC principal (*Respaldo y seguridad ▸ Importar llave*). |
| Cinco contraseñas erróneas | El inicio de sesión se bloquea 20 s (protección contra fuerza bruta). |

## 7. Estructura de carpetas
```
SIGEPOSTA/
├─ SIGEPOSTA.sln / SIGEPOSTA.csproj     Proyecto de Visual Studio
├─ COMPILAR_Y_EJECUTAR.bat              Compila y abre sin Visual Studio
├─ bin/SIGEPOSTA.exe                    Ejecutable
├─ Database/SIGEPOSTA.sql               Script de BD (tablas, SPs, datos base)
├─ Negocio/      Dominio, reglas, colecciones, permisos
├─ Seguridad/    Cifrado, contraseñas, almacenamiento aislado
├─ Respaldo/     XML + GZip + AES
├─ Datos/        ADO.NET: repositorios y transacciones
└─ Presentacion/ Formularios Windows Forms
```
