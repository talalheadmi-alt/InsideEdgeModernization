/*
  Adds the "Dashboard" permission menu that guards the portal home dashboard (GET /api/dashboard*).

  It goes through dbo.usp_security_i_u_menu_operation, as the Menu Master screen does, so the rows look like the
  WinForms ones: one menu row, its menu operation (oper_name = menu_name) and a role_oper_perm row of 'N' for every role.
  display_ind = 'N' keeps it out of the legacy and portal menus (like "ApproveInvoice"); it only carries the permission.
  Afterwards grant View on "Dashboard" to the roles that should see the dashboard (Role Permissions screen).

  Safe to run twice: it does nothing when the menu already exists.
  Usage: sqlcmd -S <server> -d InsidEdge -E -C -i docs/sql/add-dashboard-menu.sql -v UserId=<employee id>
*/
SET NOCOUNT ON;

IF NOT EXISTS (SELECT 1 FROM dbo.menu WHERE menu_name = 'Dashboard')
BEGIN
    EXEC dbo.usp_security_i_u_menu_operation
        @menu_id = 0,
        @menu_name = 'Dashboard',
        @menu_desc = 'Portal home dashboard',
        @display_menu_name = 'Dashboard',
        @parent_menu_id = NULL,
        @display_ind = 'N',
        @active_ind = 'Y',
        @oper_id = 0,
        @oper_name = 'Dashboard',
        @last_update_userid = $(UserId),
        @mode = 'I',
        @table_type = 'M';
END;

SELECT m.menu_id, m.menu_name, m.display_ind, m.active_ind, o.oper_id,
       (SELECT COUNT(*) FROM dbo.role_oper_perm p WHERE p.oper_id = o.oper_id) AS role_rows
FROM dbo.menu m
JOIN dbo.operation o ON o.menu_id = m.menu_id AND o.oper_name = m.menu_name
WHERE m.menu_name = 'Dashboard';
