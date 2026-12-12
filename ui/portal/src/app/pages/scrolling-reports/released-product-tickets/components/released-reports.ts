import { formatDate } from '../../../../shared/utils/format';
import { formatToMask } from '../../../../shared/utils/input-mask';
import { escapeHtml, htmlTable, lines } from '../../shared/print-window';
import { After5PmTicket, PickingTicket, PickingTicketAddress } from '../models/released-product-tickets.models';

/** "MM/dd/yyyy hh:mm tt", the legacy server time of a printed picking ticket. */
export function legacyDateTime(value: string): string {
  const date = new Date(value);
  if (Number.isNaN(date.getTime())) return '';
  const pad = (n: number): string => String(n).padStart(2, '0');
  const hours = date.getHours() % 12 || 12;
  return `${pad(date.getMonth() + 1)}/${pad(date.getDate())}/${date.getFullYear()} ${pad(hours)}:${pad(date.getMinutes())} ${date.getHours() < 12 ? 'AM' : 'PM'}`;
}

/** "MM/dd/yyyy" (legacy CDate(due_dt).ToString("MM/dd/yyyy")). */
export function legacyDate(value: string | null): string {
  if (!value) return '';
  const [year, month, day] = value.slice(0, 10).split('-');
  return year && month && day ? `${month}/${day}/${year}` : '';
}

/** A name and address block: name, address lines, "city, state zip". */
function address(block: PickingTicketAddress): string {
  const cityLine = `${block.city ?? ''}, ${block.state ?? ''} ${block.zip ?? ''}`;
  return [block.name, block.address1, block.address2, cityLine]
    .filter((line) => line !== null && line !== undefined && String(line).trim() !== '')
    .map((line) => escapeHtml(line))
    .join('<br />');
}

/** One page per ticket, as legacy RptPickingTkt.rdlc printed each ticket separately. */
export function pickingTicketsHtml(tickets: PickingTicket[]): string {
  return tickets
    .map((t) => {
      const products = htmlTable(
        ['Product ID', 'Description', 'Ownership', 'Condition', 'Qty Ord', 'Serial?', 'QOH', 'Type', 'Location', 'Serial Numbers', 'Comments'],
        t.lines.map((l) => [
          escapeHtml(l.productId),
          escapeHtml(l.description),
          escapeHtml(l.ownership),
          escapeHtml(l.condition),
          escapeHtml(l.quantityOrdered),
          escapeHtml(l.serialIndicator),
          escapeHtml(l.quantityOnHand),
          escapeHtml(l.typeIndicator),
          escapeHtml(l.location),
          lines(l.serials),
          lines(l.comments),
        ]),
      );
      const clientContract = t.showClientContract
        ? `<div><span class="strong">Client:</span> ${escapeHtml(t.clientName)}</div><div><span class="strong">Contract:</span> ${escapeHtml(t.contractName)}</div>`
        : '';
      return (
        `<section class="page">` +
        `<h1>Picking Ticket</h1>` +
        `<div class="grid">` +
        `<div><span class="strong">Ticket #:</span> ${escapeHtml(t.ticketNumber)}</div>` +
        `<div><span class="strong">Order #:</span> ${escapeHtml(t.orderNumber)}</div>` +
        `<div><span class="strong">Printed:</span> ${escapeHtml(legacyDateTime(t.printedAt))}</div>` +
        `<div><span class="strong">Due Date:</span> ${escapeHtml(legacyDate(t.dueDate))}</div>` +
        `<div><span class="strong">Acuative Contact:</span> ${escapeHtml(t.acuativeContact)}</div>` +
        `<div><span class="strong">Site Code:</span> ${escapeHtml(t.siteCode)}</div>` +
        `<div><span class="strong">Reference #:</span> ${escapeHtml(t.referenceNumber)}</div>` +
        `<div><span class="strong">Store #:</span> ${escapeHtml(t.storeNumber)}</div>` +
        `<div><span class="strong">PO #:</span> ${escapeHtml(t.poNumber)}</div>` +
        clientContract +
        `</div>` +
        `<div class="grid muted">` +
        `<div><div class="strong">${escapeHtml(t.customerCaption)}</div>${address(t.customer)}` +
        `<div>Attn: ${escapeHtml(t.customer.contact)}</div><div>Phone: ${escapeHtml(formatToMask(t.customer.phone, t.customer.phoneMask))}</div></div>` +
        `<div><div class="strong">Ship To:</div>${address(t.shipTo)}` +
        `<div>Contact: ${escapeHtml(t.shipTo.contact)}</div><div>Phone: ${escapeHtml(formatToMask(t.shipTo.phone, t.shipTo.phoneMask))}</div></div>` +
        `</div>` +
        `<div class="muted"><span class="strong">Ship Via:</span> ${escapeHtml(t.shipVia)}</div>` +
        (t.stagingNote ? `<div class="note">${escapeHtml(t.stagingNote)}</div>` : '') +
        `<div class="muted"><span class="strong">Comments:</span> ${lines(t.comments)}</div>` +
        products +
        `</section>`
      );
    })
    .join('');
}

/** Legacy ReportAfter5PM.rdlc: the tickets released but not yet shipped with their products. */
export function after5PmHtml(warehouse: string, tickets: After5PmTicket[]): string {
  const body = tickets
    .map((t) => {
      const header = htmlTable(
        ['Order #', 'Ticket #', 'Due Date', 'Status', t.customerCaption, 'Operations Contact', ''],
        [
          [
            escapeHtml(t.orderNumber),
            escapeHtml(t.ticketNumber),
            escapeHtml(formatDate(t.dueDate)),
            escapeHtml(t.status),
            escapeHtml(t.customer),
            escapeHtml(t.operationsContact),
            escapeHtml(t.shipVia),
          ],
        ],
      );
      const products = htmlTable(
        ['Product Id', 'Manuf', 'Description', 'Qty Ord'],
        t.products.map((p) => [escapeHtml(p.productId), escapeHtml(p.manufacturer), escapeHtml(p.description), escapeHtml(p.quantityOrdered)]),
      );
      const staging = t.inStaging ? `<div class="note">CURRENTLY IN STAGING</div>` : '';
      return `<div class="muted">${header}${staging}${products}<div><span class="strong">Comments:</span> ${lines(t.comments)}</div></div>`;
    })
    .join('');
  return (
    `<h1>The 5:00 PM Report Released But not Yet Shipped for ${escapeHtml(warehouse)}</h1>` +
    body +
    `<p class="muted strong">*********End of 5PM Report****************</p>`
  );
}
