-- Run with sqlcmd from the SIMS repository root, on the approved target.
-- Filtered indexes require these settings for the whole connection, including the EF script's GO batches.
:ON ERROR EXIT
SET ANSI_NULLS ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET ARITHABORT ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET QUOTED_IDENTIFIER ON;
SET NUMERIC_ROUNDABORT OFF;
GO
:r "database/references/AccountWorkflowUpgrade.sql"
