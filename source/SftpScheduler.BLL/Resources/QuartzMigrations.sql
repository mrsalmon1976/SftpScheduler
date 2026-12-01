--**-- Quartz 3.17: misfire original fire time (database/migrations/3.17/add_misfire_orig_fire_time_sqlite.sql)
ALTER TABLE QRTZ_TRIGGERS ADD COLUMN MISFIRE_ORIG_FIRE_TIME INTEGER NULL;
--**-- Quartz 3.18: execution groups (database/migrations/3.18/add_execution_group_sqlite.sql)
ALTER TABLE QRTZ_TRIGGERS ADD COLUMN EXECUTION_GROUP NVARCHAR(200) NULL;
--**--
ALTER TABLE QRTZ_FIRED_TRIGGERS ADD COLUMN EXECUTION_GROUP NVARCHAR(200) NULL;
--**-- Quartz 3.19: preferred node / node affinity (database/migrations/3.19/add_preferred_node_sqlite.sql)
ALTER TABLE QRTZ_TRIGGERS ADD COLUMN PREFERRED_NODE NVARCHAR(200) NULL;
--**--
ALTER TABLE QRTZ_TRIGGERS ADD COLUMN PREFERRED_NODE_AUTO BIT NOT NULL DEFAULT 0;
