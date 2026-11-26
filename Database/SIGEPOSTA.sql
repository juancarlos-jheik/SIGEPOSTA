/* ============================================================================
   SIGEPOSTA - Sistema Integral de Gestión para las Postas de Salud del Ayacucho Urbano
   Script de base de datos para SQL Server / SQL Server Express / LocalDB
   (La aplicación ejecuta este mismo script automáticamente la primera vez.)

   Tablas: Posta, Persona, Paciente, PersonalSalud, Usuario, Cita, Atencion,
           Medicamento, MovimientoInventario, AuditoriaAcceso
   Procedimientos almacenados: usp_PacientesAtendidosPorPosta, usp_MedicamentosStockCritico

   Nota de seguridad: el DNI y el diagnóstico NUNCA se guardan en texto plano.
   DniCifrado / DiagnosticoCifrado / TratamientoCifrado son VARBINARY (AES + HMAC)
   y DniHash (HMAC-SHA256) permite buscar/evitar duplicados sin descifrar.
   ========================================================================== */
IF DB_ID('SIGEPOSTA') IS NULL CREATE DATABASE SIGEPOSTA;
GO
USE SIGEPOSTA;
GO

/* ---------------------------------------------------------------- Posta -- */
IF OBJECT_ID('dbo.Posta','U') IS NULL
CREATE TABLE dbo.Posta(
    IdPosta     INT IDENTITY(1,1) CONSTRAINT PK_Posta PRIMARY KEY,
    Nombre      NVARCHAR(100) NOT NULL,
    Direccion   NVARCHAR(150) NOT NULL,
    Distrito    NVARCHAR(60)  NOT NULL,
    Categoria   CHAR(3)       NOT NULL CONSTRAINT CK_Posta_Categoria CHECK (Categoria IN ('I-1','I-2','I-3')),
    Responsable NVARCHAR(100) NOT NULL,
    Activo      BIT           NOT NULL CONSTRAINT DF_Posta_Activo DEFAULT 1
);
GO

/* -------------------------------------------------------------- Persona -- */
/* Una fila por persona real de la red (evita historias duplicadas entre postas) */
IF OBJECT_ID('dbo.Persona','U') IS NULL
CREATE TABLE dbo.Persona(
    IdPersona       INT IDENTITY(1,1) CONSTRAINT PK_Persona PRIMARY KEY,
    DniCifrado      VARBINARY(256) NOT NULL,
    DniHash         CHAR(64)       NOT NULL CONSTRAINT UQ_Persona_DniHash UNIQUE,
    Nombres         NVARCHAR(80)   NOT NULL,
    Apellidos       NVARCHAR(80)   NOT NULL,
    FechaNacimiento DATE           NOT NULL,
    Sexo            CHAR(1)        NOT NULL CONSTRAINT CK_Persona_Sexo CHECK (Sexo IN ('M','F')),
    Telefono        NVARCHAR(15)   NULL
);
GO

/* ------------------------------------------------------------- Paciente -- */
IF OBJECT_ID('dbo.Paciente','U') IS NULL
CREATE TABLE dbo.Paciente(
    IdPaciente      INT IDENTITY(1,1) CONSTRAINT PK_Paciente PRIMARY KEY,
    IdPersona       INT NOT NULL,
    NumeroHistoria  AS ('HC-' + RIGHT('000000' + CAST(IdPaciente AS VARCHAR(10)), 6)) PERSISTED,
    Direccion       NVARCHAR(150) NULL,
    IdPostaAsignada INT NOT NULL CONSTRAINT FK_Paciente_Posta REFERENCES dbo.Posta(IdPosta),
    TieneSIS        BIT NOT NULL CONSTRAINT DF_Paciente_SIS DEFAULT 0,
    Gestante        BIT NOT NULL CONSTRAINT DF_Paciente_Gestante DEFAULT 0,
    FechaRegistro   DATETIME NOT NULL CONSTRAINT DF_Paciente_Fecha DEFAULT GETDATE(),
    CONSTRAINT UQ_Paciente_Persona UNIQUE (IdPersona),
    CONSTRAINT FK_Paciente_Persona FOREIGN KEY (IdPersona) REFERENCES dbo.Persona(IdPersona)
);
GO

/* -------------------------------------------------------- PersonalSalud -- */
IF OBJECT_ID('dbo.PersonalSalud','U') IS NULL
CREATE TABLE dbo.PersonalSalud(
    IdPersonal        INT IDENTITY(1,1) CONSTRAINT PK_PersonalSalud PRIMARY KEY,
    IdPersona         INT NOT NULL,
    IdPosta           INT NOT NULL CONSTRAINT FK_Personal_Posta REFERENCES dbo.Posta(IdPosta),
    Cargo             VARCHAR(15) NOT NULL CONSTRAINT CK_Personal_Cargo
                          CHECK (Cargo IN ('Medico','Enfermero','Obstetra','Tecnico','Administrativo')),
    CodigoColegiatura NVARCHAR(20) NULL,
    EspecialidadOArea NVARCHAR(80) NULL,
    Activo            BIT NOT NULL CONSTRAINT DF_Personal_Activo DEFAULT 1,
    CONSTRAINT UQ_Personal_Persona UNIQUE (IdPersona),
    CONSTRAINT FK_Personal_Persona FOREIGN KEY (IdPersona) REFERENCES dbo.Persona(IdPersona)
);
GO

/* -------------------------------------------------------------- Usuario -- */
IF OBJECT_ID('dbo.Usuario','U') IS NULL
CREATE TABLE dbo.Usuario(
    IdUsuario     INT IDENTITY(1,1) CONSTRAINT PK_Usuario PRIMARY KEY,
    NombreUsuario NVARCHAR(30) NOT NULL CONSTRAINT UQ_Usuario_Nombre UNIQUE,
    ClaveHash     VARBINARY(32) NOT NULL,      -- PBKDF2 (10 000 iteraciones)
    Sal           VARBINARY(16) NOT NULL,
    Rol           VARCHAR(15)   NOT NULL CONSTRAINT CK_Usuario_Rol
                      CHECK (Rol IN ('Administrador','Admision','Enfermera','Obstetra','Medico')),
    IdPersonal    INT NULL CONSTRAINT FK_Usuario_Personal REFERENCES dbo.PersonalSalud(IdPersonal),
    Activo        BIT NOT NULL CONSTRAINT DF_Usuario_Activo DEFAULT 1
);
GO

/* ----------------------------------------------------------------- Cita -- */
IF OBJECT_ID('dbo.Cita','U') IS NULL
CREATE TABLE dbo.Cita(
    IdCita        INT IDENTITY(1,1) CONSTRAINT PK_Cita PRIMARY KEY,
    IdPaciente    INT NOT NULL CONSTRAINT FK_Cita_Paciente REFERENCES dbo.Paciente(IdPaciente),
    IdPersonal    INT NULL     CONSTRAINT FK_Cita_Personal REFERENCES dbo.PersonalSalud(IdPersonal),
    IdPosta       INT NOT NULL CONSTRAINT FK_Cita_Posta REFERENCES dbo.Posta(IdPosta),
    Fecha         DATE NOT NULL,
    Hora          TIME(0) NOT NULL,
    Consultorio   NVARCHAR(40) NOT NULL,
    Estado        VARCHAR(12) NOT NULL CONSTRAINT DF_Cita_Estado DEFAULT 'Programada'
                      CONSTRAINT CK_Cita_Estado CHECK (Estado IN ('Programada','EnCola','EnAtencion','Atendida','Cancelada')),
    Prioridad     TINYINT NOT NULL CONSTRAINT DF_Cita_Prioridad DEFAULT 0
                      CONSTRAINT CK_Cita_Prioridad CHECK (Prioridad IN (0,1,2)),   -- 0 Normal, 1 Prioritaria, 2 Emergencia
    HoraLlegada   DATETIME NULL,
    TriajeNotas   NVARCHAR(250) NULL,
    Motivo        NVARCHAR(150) NULL,
    FechaCreacion DATETIME NOT NULL CONSTRAINT DF_Cita_Creacion DEFAULT GETDATE()
);
GO
/* Un profesional no puede tener dos citas vigentes a la misma fecha y hora */
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'UX_Cita_Personal_Horario' AND object_id = OBJECT_ID('dbo.Cita'))
CREATE UNIQUE INDEX UX_Cita_Personal_Horario ON dbo.Cita(IdPersonal, Fecha, Hora)
    WHERE IdPersonal IS NOT NULL AND Estado <> 'Cancelada';
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Cita_Posta_Fecha' AND object_id = OBJECT_ID('dbo.Cita'))
CREATE INDEX IX_Cita_Posta_Fecha ON dbo.Cita(IdPosta, Fecha) INCLUDE (Estado, IdPaciente);
GO

/* ------------------------------------------------------------- Atencion -- */
IF OBJECT_ID('dbo.Atencion','U') IS NULL
CREATE TABLE dbo.Atencion(
    IdAtencion         INT IDENTITY(1,1) CONSTRAINT PK_Atencion PRIMARY KEY,
    IdCita             INT NOT NULL,
    IdPaciente         INT NOT NULL CONSTRAINT FK_Atencion_Paciente REFERENCES dbo.Paciente(IdPaciente),
    IdPersonal         INT NOT NULL CONSTRAINT FK_Atencion_Personal REFERENCES dbo.PersonalSalud(IdPersonal),
    IdPosta            INT NOT NULL CONSTRAINT FK_Atencion_Posta REFERENCES dbo.Posta(IdPosta),
    FechaIngreso       DATETIME NOT NULL,
    FechaEgreso        DATETIME NOT NULL,
    DiagnosticoCifrado VARBINARY(MAX) NOT NULL,   -- "CIE10|descripción" cifrado (RB-001)
    TratamientoCifrado VARBINARY(MAX) NOT NULL,
    NumeroFUA          NVARCHAR(30) NULL,
    EsEmergencia       BIT NOT NULL CONSTRAINT DF_Atencion_Emerg DEFAULT 0,
    Derivado           BIT NOT NULL CONSTRAINT DF_Atencion_Deriv DEFAULT 0,
    DestinoDerivacion  NVARCHAR(100) NULL,
    CONSTRAINT UQ_Atencion_Cita UNIQUE (IdCita),
    CONSTRAINT FK_Atencion_Cita FOREIGN KEY (IdCita) REFERENCES dbo.Cita(IdCita)
);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Atencion_Paciente' AND object_id = OBJECT_ID('dbo.Atencion'))
CREATE INDEX IX_Atencion_Paciente ON dbo.Atencion(IdPaciente, FechaEgreso);
GO

/* ---------------------------------------------------------- Medicamento -- */
IF OBJECT_ID('dbo.Medicamento','U') IS NULL
CREATE TABLE dbo.Medicamento(
    IdMedicamento    INT IDENTITY(1,1) CONSTRAINT PK_Medicamento PRIMARY KEY,
    IdPosta          INT NOT NULL CONSTRAINT FK_Medicamento_Posta REFERENCES dbo.Posta(IdPosta),
    Nombre           NVARCHAR(100) NOT NULL,
    Presentacion     NVARCHAR(50)  NULL,
    StockActual      INT NOT NULL CONSTRAINT CK_Medicamento_Stock CHECK (StockActual >= 0),
    StockMinimo      INT NOT NULL CONSTRAINT DF_Medicamento_Min DEFAULT 10 CONSTRAINT CK_Medicamento_Min CHECK (StockMinimo >= 0),
    FechaVencimiento DATE NOT NULL,
    Activo           BIT NOT NULL CONSTRAINT DF_Medicamento_Activo DEFAULT 1
);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'UX_Medicamento_Lote' AND object_id = OBJECT_ID('dbo.Medicamento'))
CREATE UNIQUE INDEX UX_Medicamento_Lote ON dbo.Medicamento(IdPosta, Nombre, FechaVencimiento);
GO

/* ------------------------------------------------- MovimientoInventario -- */
IF OBJECT_ID('dbo.MovimientoInventario','U') IS NULL
CREATE TABLE dbo.MovimientoInventario(
    IdMovimiento  INT IDENTITY(1,1) CONSTRAINT PK_Movimiento PRIMARY KEY,
    IdMedicamento INT NOT NULL CONSTRAINT FK_Mov_Medicamento REFERENCES dbo.Medicamento(IdMedicamento),
    Tipo          VARCHAR(7) NOT NULL CONSTRAINT CK_Mov_Tipo CHECK (Tipo IN ('Ingreso','Salida')),
    Cantidad      INT NOT NULL CONSTRAINT CK_Mov_Cantidad CHECK (Cantidad > 0),
    Fecha         DATETIME NOT NULL CONSTRAINT DF_Mov_Fecha DEFAULT GETDATE(),
    Motivo        NVARCHAR(150) NULL,
    IdAtencion    INT NULL CONSTRAINT FK_Mov_Atencion REFERENCES dbo.Atencion(IdAtencion),
    IdUsuario     INT NULL CONSTRAINT FK_Mov_Usuario REFERENCES dbo.Usuario(IdUsuario)
);
GO

/* ------------------------------------------------------ AuditoriaAcceso -- */
/* RB-002: trazabilidad de quién accede a información clínica */
IF OBJECT_ID('dbo.AuditoriaAcceso','U') IS NULL
CREATE TABLE dbo.AuditoriaAcceso(
    IdAuditoria INT IDENTITY(1,1) CONSTRAINT PK_Auditoria PRIMARY KEY,
    Fecha       DATETIME NOT NULL CONSTRAINT DF_Auditoria_Fecha DEFAULT GETDATE(),
    Usuario     NVARCHAR(30) NULL,
    Accion      NVARCHAR(40) NOT NULL,
    Detalle     NVARCHAR(250) NULL
);
GO

/* ---------------------------------------------- Procedimientos almacenados */
IF OBJECT_ID('dbo.usp_PacientesAtendidosPorPosta','P') IS NOT NULL DROP PROCEDURE dbo.usp_PacientesAtendidosPorPosta;
GO
CREATE PROCEDURE dbo.usp_PacientesAtendidosPorPosta
    @Desde DATE,
    @Hasta DATE
AS
BEGIN
    SET NOCOUNT ON;
    SELECT  p.Nombre                                   AS Posta,
            p.Distrito                                 AS Distrito,
            COUNT(a.IdAtencion)                        AS Atenciones,
            COUNT(DISTINCT a.IdPaciente)               AS PacientesDistintos,
            ISNULL(SUM(CAST(a.EsEmergencia AS INT)),0) AS Emergencias,
            ISNULL(SUM(CAST(a.Derivado AS INT)),0)     AS Derivaciones
    FROM dbo.Posta p
    LEFT JOIN dbo.Atencion a
           ON a.IdPosta = p.IdPosta
          AND CAST(a.FechaEgreso AS DATE) BETWEEN @Desde AND @Hasta
    GROUP BY p.IdPosta, p.Nombre, p.Distrito
    ORDER BY p.Nombre;
END
GO

IF OBJECT_ID('dbo.usp_MedicamentosStockCritico','P') IS NOT NULL DROP PROCEDURE dbo.usp_MedicamentosStockCritico;
GO
CREATE PROCEDURE dbo.usp_MedicamentosStockCritico
    @IdPosta INT = NULL,
    @DiasVencimiento INT = 30
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @Hoy DATE = CAST(GETDATE() AS DATE);
    SELECT  po.Nombre AS Posta,
            m.Nombre  AS Medicamento,
            m.Presentacion,
            m.StockActual,
            m.StockMinimo,
            m.FechaVencimiento,
            CASE WHEN m.FechaVencimiento < @Hoy THEN 'VENCIDO'
                 WHEN m.StockActual = 0 THEN 'AGOTADO'
                 WHEN m.StockActual < m.StockMinimo THEN 'STOCK BAJO'
                 ELSE 'POR VENCER' END AS Alerta
    FROM dbo.Medicamento m
    JOIN dbo.Posta po ON po.IdPosta = m.IdPosta
    WHERE m.Activo = 1
      AND (@IdPosta IS NULL OR m.IdPosta = @IdPosta)
      AND (m.StockActual < m.StockMinimo OR m.FechaVencimiento <= DATEADD(DAY, @DiasVencimiento, @Hoy))
    ORDER BY po.Nombre, m.Nombre;
END
GO

/* ------------------------------------------------- Datos iniciales (red) */
/* Postas urbanas de Ayacucho mencionadas en el caso de estudio (datos ficticios con fines académicos) */
IF NOT EXISTS (SELECT 1 FROM dbo.Posta)
BEGIN
    INSERT INTO dbo.Posta(Nombre, Direccion, Distrito, Categoria, Responsable) VALUES
    (N'PS. 24 de Junio - M.R. San Juan Bautista', N'Zona 24 de Junio, San Juan Bautista', N'San Juan Bautista',          'I-2', N'Lic. Gladys Huamán Ccente'),
    (N'Puesto de Salud Carmen Alto',              N'Carmen Alto, Ayacucho',                N'Carmen Alto',                'I-2', N'Dr. Jorge Quispe Lizarbe'),
    (N'Centro de Salud Andrés Avelino Cáceres',   N'Andrés Avelino Cáceres, Ayacucho',     N'Andrés Avelino Cáceres',     'I-3', N'Dra. Patricia Vargas Medina'),
    (N'Puesto de Salud Jesús Nazareno',           N'Jesús Nazareno, Ayacucho',             N'Jesús Nazareno',             'I-2', N'Lic. Wilber Ccahuana Pérez'),
    (N'Puesto de Salud San Sebastián',            N'Barrio San Sebastián, Ayacucho',       N'Ayacucho',                   'I-1', N'Obst. Teresa Palomino Ayala');
END
GO

/* Inventario inicial por posta (algunos ítems con stock bajo / próximos a vencer para demostrar las alertas) */
IF NOT EXISTS (SELECT 1 FROM dbo.Medicamento)
BEGIN
    INSERT INTO dbo.Medicamento(IdPosta, Nombre, Presentacion, StockActual, StockMinimo, FechaVencimiento)
    SELECT p.IdPosta, m.Nombre, m.Presentacion,
           m.Stock + (p.IdPosta % 3) * 20, m.Minimo,
           DATEADD(DAY, m.Dias + p.IdPosta * 15, CAST(GETDATE() AS DATE))
    FROM dbo.Posta p
    CROSS JOIN (VALUES
        (N'Paracetamol',                   N'500 mg tableta',          400, 100, 420),
        (N'Ibuprofeno',                    N'400 mg tableta',          300,  80, 380),
        (N'Amoxicilina',                   N'500 mg cápsula',          250,  80, 300),
        (N'Azitromicina',                  N'500 mg tableta',          120,  40, 330),
        (N'Cotrimoxazol',                  N'400/80 mg tableta',       200,  60, 360),
        (N'Metronidazol',                  N'500 mg tableta',          150,  50, 400),
        (N'Sales de rehidratación oral',   N'sobre',                   180,  60, 270),
        (N'Zinc sulfato',                  N'20 mg tableta',           160,  50, 300),
        (N'Sulfato ferroso',               N'300 mg tableta',          500, 150, 450),
        (N'Ácido fólico',                  N'0.5 mg tableta',          350, 100, 440),
        (N'Salbutamol',                    N'100 mcg inhalador',        60,  20, 360),
        (N'Loratadina',                    N'10 mg tableta',           200,  60, 390),
        (N'Omeprazol',                     N'20 mg cápsula',           220,  70, 340),
        (N'Albendazol',                    N'400 mg tableta',          140,  40, 310),
        (N'Metformina',                    N'850 mg tableta',          260,  80, 410),
        (N'Enalapril',                     N'10 mg tableta',           240,  80, 400)
    ) AS m(Nombre, Presentacion, Stock, Minimo, Dias);

    /* Casos de demostración de alertas en la posta 1 */
    UPDATE dbo.Medicamento SET StockActual = 6 WHERE IdPosta = 1 AND Nombre = N'Sales de rehidratación oral';
    UPDATE dbo.Medicamento SET FechaVencimiento = DATEADD(DAY, 12, CAST(GETDATE() AS DATE)) WHERE IdPosta = 1 AND Nombre = N'Zinc sulfato';
    UPDATE dbo.Medicamento SET StockActual = 0 WHERE IdPosta = 1 AND Nombre = N'Salbutamol';
END
GO
