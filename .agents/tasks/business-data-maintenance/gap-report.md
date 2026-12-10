# Business Data Maintenance: legacy vs new (gap report)

Legacy source (read only): `C:\Users\talhadmi\source\repos\insidedge-wcf-develop_new\insidedge-wcf-develop_new\Acuative.InsidEdge`
- Menu: `TelSource.InsidEdge.PresentationTier\MainForm.cs` ~line 1201 `case "BusinessData Maintenance"` opens `Utilities\XmlMaintenance.cs` (form title "Xml Maintenance").
- Data: `TelSource.InsidEdge.RemotingServer\BusinessData.xml` (root `BUSINESSDATA`, 76 child roots, ~330 rows). Served by `BusinessTier\AssignPermissionProcess.cs` `GetBusinessXml()` / `SaveBusinessXml()`. Loaded once at login (`MainForm.cs` ~1867) into `MainController.BusinessXmlData` (DataSet).
- Consumers: `CommonUtility.GetBusinessTable(root, controller)` (throws "Business Data is not found in the XML file or in incorrect format please revise it." when the root is missing), `GenericMaintanceForm.cs`, `MaintainUnified.cs` (CLNINVFREQ, CLNINVTYPE), `ClientContract.cs`.

## Legacy behaviour (every feature to implement)

| # | Legacy feature | New implementation |
|---|---|---|
| 1 | Menu "BusinessData Maintenance" opens the screen | `LegacyMenus.BusinessData`, `SetupCatalog.Screens` -> route `business-data`, portal `menu-screens.ts` key `businessdata maintenance` |
| 2 | Combo "Business Data Roots" (label tLabel1) lists every root of the XML, in file order | list of roots (name + row count), file order |
| 3 | Grid of the selected root; columns in order: Seq Num (SEQ_NUM), Display Member (DISPLAY_MEMBER), Value Member (VALUE_MEMBER), Comment (COMMENT); all editable text; rows in file order (not sorted); AllowUserToAddRows=false | editable table with the same four captions/order |
| 4 | Button "Add Value": appends one blank row (all four empty) | "Add Value" |
| 5 | Row delete: grid does not disable AllowUserToDeleteRows, so a row can be deleted with the Delete key; there is no button and no root delete | per-row remove control; NO delete-root control |
| 6 | Label "Name of Root:" + textbox + button " Add Node" (trimmed). Empty -> "Enter Node Name." Creates a root with the 4 columns and selects it. No duplicate check (DataSet throws on a duplicate name, case-insensitive) | "Add Node" with the same messages; duplicate names (case-insensitive) and names that are not valid XML element names are rejected (these would corrupt the file in legacy; documented deviation) |
| 7 | Save validates ONLY the rows of the displayed root: empty Display -> "Please Enter Display Member in row {n}" (n = 0-based grid row index), empty Value -> "Please Enter Value Member in row {n}". Seq and Comment are not required, not validated as numbers | same messages, same 0-based index, server and client |
| 8 | Save confirm: title "Confirm Save", text "You are about to change the sensitive Business data required for the program\n Are really sure you want to save the change?", Yes/No; success box "Business Data Saved" | `ConfirmDialogService` with these texts, `ToastService` "Business Data Saved" |
| 9 | Save writes the whole dataset with `GetXml()`; a root that has no rows is not written, so a node added without values disappears and a root whose rows were all deleted vanishes | PUT /api/business-data/{root} replaces one root; empty rows removes the root (or stores nothing for a new root). Same net effect |
| 10 | No default values, no dropdowns other than the roots combo, no concurrency check (last writer wins) | same; no row version |
| 11 | Who can edit: menu permission only (BaseForm view mode). New: menu `BusinessData Maintenance` View for GET, Update for PUT, like other hand-built screens | `RequirePermission(LegacyMenus.BusinessData, View / Update)` |
| 12 | Delete rules: no delete of roots, only grid-row delete before Save | see 5 |
| 13 | Legacy `GetBusinessXml` string-replaces INVOICE app_lookup keys inside the XML text (a defect that can corrupt values) | NOT reproduced; documented |

## Storage decision
Legacy keeps the data in a file, not in the database. New: `IBusinessDataStore` with an XML-file implementation (same XML shape, atomic write, one lock), seeded on first use from an embedded copy of the legacy `BusinessData.xml`. No database change or migration. Path from option `BusinessData:FilePath` (default `App_Data/BusinessData.xml` under the content root).

## Existing hard-coded lists (open decision, resolved)
Legacy consumers read the maintained data, so edits reach every dropdown. Decision: the four named lists (CLNINVFREQ, CLNINVTYPE, PHONETYPESITE, EMP_SKILL_PROFICIENCY) are read from the store by the new screens, with the current hard-coded list as fallback when the root is missing or empty, so existing screens and tests keep working with unchanged default data. Other legacy roots are maintainable but have no new consumer yet.

## Status
Every row above is "to implement" at plan time; the final coder step updates this table to "implemented" with test names.
