use nutricloud
go

-- Migración incremental: agrega el soporte de bloqueo por intentos fallidos de login
-- a una base que ya fue creada con "1 - Creacion de tablas.sql" (sin tener que recrearla).

IF NOT EXISTS (
    SELECT 1 FROM sys.columns
    WHERE object_id = OBJECT_ID('dbo.usuario') AND name = 'intentos_fallidos'
)
BEGIN
    ALTER TABLE dbo.usuario ADD intentos_fallidos int NOT NULL DEFAULT 0
END
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.columns
    WHERE object_id = OBJECT_ID('dbo.usuario') AND name = 'f_bloqueo_hasta'
)
BEGIN
    ALTER TABLE dbo.usuario ADD f_bloqueo_hasta datetime NULL
END
GO
