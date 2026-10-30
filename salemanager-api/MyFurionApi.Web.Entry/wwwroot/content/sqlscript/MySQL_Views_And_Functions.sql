-- ============================================================
-- MySQL port of the original PostgreSQL scripts in this folder.
-- Originals (keep for PG): SysDirectoryItemFullInfoView.pgsql,
--   SysUserOMInfoView.pgsql, fn_update_*_layer.pgsql (6 files)
--
-- Execute with mysql CLI:
--   mysql -u root -p -D sale --default-character-set=utf8mb4 < MySQL_Views_And_Functions.sql
--
-- Notes:
--  * Code calls "SELECT fn_update_xxx_layer();" on every
--    category/tree insert+update (see *CategoryController.cs /
--    TreeController.cs), so the functions MUST exist as MySQL
--    stored functions returning an int.
--  * log_bin_trust_function_creators=1 is persisted first so that
--    DML-capable functions can be created with binary logging on.
--  * lower_case_table_names=1 on Windows: view names are stored
--    lowercase; SqlSugar resolves them case-insensitively.
-- ============================================================

USE sale;

SET PERSIST log_bin_trust_function_creators = 1;

-- ------------------------------------------------------------
-- View: dictionary item + category full info
-- ------------------------------------------------------------
DROP VIEW IF EXISTS sysdirectoryitemfullinfoview;

CREATE VIEW sysdirectoryitemfullinfoview AS
SELECT
    a.*,
    b.name AS CategoryName,
    b.code AS CategoryCode
FROM sysdirectoryitem a
LEFT JOIN sysdirectorycategory b
       ON a.categoryid = b.id AND b.isdeleted = 0
WHERE a.isdeleted = 0;

-- ------------------------------------------------------------
-- View: system user + role aggregation (replaces PG LATERAL/ARRAY_AGG)
-- ------------------------------------------------------------
DROP VIEW IF EXISTS sysuserominfoview;

CREATE VIEW sysuserominfoview AS
SELECT
    a.*,
    agg.RoleIds,
    agg.RoleNames
FROM sysuser a
LEFT JOIN (
    SELECT ru.userid AS userid,
           GROUP_CONCAT(ru.roleid ORDER BY ru.roleid SEPARATOR ',') AS RoleIds,
           GROUP_CONCAT(IFNULL(sr.name, '') ORDER BY ru.roleid SEPARATOR ',') AS RoleNames
    FROM sysroleuser ru
    LEFT JOIN sysrole sr
           ON sr.id = ru.roleid AND sr.isdeleted = 0
    WHERE ru.isdeleted = 0
    GROUP BY ru.userid
) agg ON agg.userid = a.id
WHERE a.isdeleted = 0;

-- ============================================================
-- 6 tree-layer maintenance functions (recursive CTE rewrite)
-- ============================================================

DELIMITER $$

DROP FUNCTION IF EXISTS fn_update_customer_category_layer$$
CREATE FUNCTION fn_update_customer_category_layer() RETURNS INT
    MODIFIES SQL DATA
BEGIN
    UPDATE customercategory q
    JOIN (
        WITH RECURSIVE p AS (
            SELECT a.id, a.name, CAST('' AS CHAR(255)) AS parentname,
                   CONCAT('|', a.id, '|') AS fullid,
                   a.name AS fullname, 1 AS levelno,
                   CAST(a.orderno AS CHAR) AS fullorderno
            FROM customercategory a
            WHERE a.parentid = 0
            UNION ALL
            SELECT a.id, a.name, p.name,
                   CONCAT(p.fullid, a.id, '|'),
                   CONCAT(p.fullname, '|', a.name),
                   p.levelno + 1,
                   CONCAT(p.fullorderno, '|', a.orderno)
            FROM customercategory a
            JOIN p ON a.parentid = p.id
        )
        SELECT p.id, p.parentname, p.fullid, p.fullname, p.levelno, p.fullorderno FROM p
    ) t ON q.id = t.id
    SET q.parentname  = LEFT(t.parentname, 255),
        q.fullid      = LEFT(t.fullid, 1000),
        q.fullname    = LEFT(t.fullname, 1000),
        q.levelno     = t.levelno,
        q.fullorderno = LEFT(t.fullorderno, 1000);
    RETURN ROW_COUNT();
END$$

DROP FUNCTION IF EXISTS fn_update_product_category_layer$$
CREATE FUNCTION fn_update_product_category_layer() RETURNS INT
    MODIFIES SQL DATA
BEGIN
    UPDATE productcategory q
    JOIN (
        WITH RECURSIVE p AS (
            SELECT a.id, a.name, CAST('' AS CHAR(255)) AS parentname,
                   CONCAT('|', a.id, '|') AS fullid,
                   a.name AS fullname, 1 AS levelno,
                   CAST(a.orderno AS CHAR) AS fullorderno
            FROM productcategory a
            WHERE a.parentid = 0
            UNION ALL
            SELECT a.id, a.name, p.name,
                   CONCAT(p.fullid, a.id, '|'),
                   CONCAT(p.fullname, '|', a.name),
                   p.levelno + 1,
                   CONCAT(p.fullorderno, '|', a.orderno)
            FROM productcategory a
            JOIN p ON a.parentid = p.id
        )
        SELECT p.id, p.parentname, p.fullid, p.fullname, p.levelno, p.fullorderno FROM p
    ) t ON q.id = t.id
    SET q.parentname  = LEFT(t.parentname, 255),
        q.fullid      = LEFT(t.fullid, 1000),
        q.fullname    = LEFT(t.fullname, 1000),
        q.levelno     = t.levelno,
        q.fullorderno = LEFT(t.fullorderno, 1000);
    RETURN ROW_COUNT();
END$$

DROP FUNCTION IF EXISTS fn_update_material_category_layer$$
CREATE FUNCTION fn_update_material_category_layer() RETURNS INT
    MODIFIES SQL DATA
BEGIN
    UPDATE materialcategory q
    JOIN (
        WITH RECURSIVE p AS (
            SELECT a.id, a.name, CAST('' AS CHAR(255)) AS parentname,
                   CONCAT('|', a.id, '|') AS fullid,
                   a.name AS fullname, 1 AS levelno,
                   CAST(a.orderno AS CHAR) AS fullorderno
            FROM materialcategory a
            WHERE a.parentid = 0
            UNION ALL
            SELECT a.id, a.name, p.name,
                   CONCAT(p.fullid, a.id, '|'),
                   CONCAT(p.fullname, '|', a.name),
                   p.levelno + 1,
                   CONCAT(p.fullorderno, '|', a.orderno)
            FROM materialcategory a
            JOIN p ON a.parentid = p.id
        )
        SELECT p.id, p.parentname, p.fullid, p.fullname, p.levelno, p.fullorderno FROM p
    ) t ON q.id = t.id
    SET q.parentname  = LEFT(t.parentname, 255),
        q.fullid      = LEFT(t.fullid, 1000),
        q.fullname    = LEFT(t.fullname, 1000),
        q.levelno     = t.levelno,
        q.fullorderno = LEFT(t.fullorderno, 1000);
    RETURN ROW_COUNT();
END$$

DROP FUNCTION IF EXISTS fn_update_supplier_category_layer$$
CREATE FUNCTION fn_update_supplier_category_layer() RETURNS INT
    MODIFIES SQL DATA
BEGIN
    UPDATE suppliercategory q
    JOIN (
        WITH RECURSIVE p AS (
            SELECT a.id, a.name, CAST('' AS CHAR(255)) AS parentname,
                   CONCAT('|', a.id, '|') AS fullid,
                   a.name AS fullname, 1 AS levelno,
                   CAST(a.orderno AS CHAR) AS fullorderno
            FROM suppliercategory a
            WHERE a.parentid = 0
            UNION ALL
            SELECT a.id, a.name, p.name,
                   CONCAT(p.fullid, a.id, '|'),
                   CONCAT(p.fullname, '|', a.name),
                   p.levelno + 1,
                   CONCAT(p.fullorderno, '|', a.orderno)
            FROM suppliercategory a
            JOIN p ON a.parentid = p.id
        )
        SELECT p.id, p.parentname, p.fullid, p.fullname, p.levelno, p.fullorderno FROM p
    ) t ON q.id = t.id
    SET q.parentname  = LEFT(t.parentname, 255),
        q.fullid      = LEFT(t.fullid, 1000),
        q.fullname    = LEFT(t.fullname, 1000),
        q.levelno     = t.levelno,
        q.fullorderno = LEFT(t.fullorderno, 1000);
    RETURN ROW_COUNT();
END$$

DROP FUNCTION IF EXISTS fn_update_directory_category_layer$$
CREATE FUNCTION fn_update_directory_category_layer() RETURNS INT
    MODIFIES SQL DATA
BEGIN
    UPDATE sysdirectorycategory q
    JOIN (
        WITH RECURSIVE p AS (
            SELECT a.id, a.name, CAST('' AS CHAR(255)) AS parentname,
                   CONCAT('|', a.id, '|') AS fullid,
                   a.name AS fullname, 1 AS levelno,
                   CAST(a.orderno AS CHAR) AS fullorderno
            FROM sysdirectorycategory a
            WHERE a.parentid = 0
            UNION ALL
            SELECT a.id, a.name, p.name,
                   CONCAT(p.fullid, a.id, '|'),
                   CONCAT(p.fullname, '|', a.name),
                   p.levelno + 1,
                   CONCAT(p.fullorderno, '|', a.orderno)
            FROM sysdirectorycategory a
            JOIN p ON a.parentid = p.id
        )
        SELECT p.id, p.parentname, p.fullid, p.fullname, p.levelno, p.fullorderno FROM p
    ) t ON q.id = t.id
    SET q.parentname  = LEFT(t.parentname, 255),
        q.fullid      = LEFT(t.fullid, 1000),
        q.fullname    = LEFT(t.fullname, 1000),
        q.levelno     = t.levelno,
        q.fullorderno = LEFT(t.fullorderno, 1000);
    RETURN ROW_COUNT();
END$$

DROP FUNCTION IF EXISTS fn_update_tree_layer$$
CREATE FUNCTION fn_update_tree_layer() RETURNS INT
    MODIFIES SQL DATA
BEGIN
    UPDATE tree q
    JOIN (
        WITH RECURSIVE p AS (
            SELECT a.id, a.name, CAST('' AS CHAR(255)) AS parentname,
                   CONCAT('|', a.id, '|') AS fullid,
                   a.name AS fullname, 1 AS levelno,
                   CAST(a.orderno AS CHAR) AS fullorderno
            FROM tree a
            WHERE a.parentid = 0
            UNION ALL
            SELECT a.id, a.name, p.name,
                   CONCAT(p.fullid, a.id, '|'),
                   CONCAT(p.fullname, '|', a.name),
                   p.levelno + 1,
                   CONCAT(p.fullorderno, '|', a.orderno)
            FROM tree a
            JOIN p ON a.parentid = p.id
        )
        SELECT p.id, p.parentname, p.fullid, p.fullname, p.levelno, p.fullorderno FROM p
    ) t ON q.id = t.id
    SET q.parentname  = LEFT(t.parentname, 255),
        q.fullid      = LEFT(t.fullid, 1000),
        q.fullname    = LEFT(t.fullname, 1000),
        q.levelno     = t.levelno,
        q.fullorderno = LEFT(t.fullorderno, 1000);
    RETURN ROW_COUNT();
END$$

DELIMITER ;
