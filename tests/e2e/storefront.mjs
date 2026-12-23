// End-to-end: the storefront (dist/StorefrontApp.wasm) in a real Chromium.  Everything is drawn on one canvas, so it is driven by pointer and key events at the places the module itself reports
// (`probeX`/`probeY`: the centre of the n-th choice, button, field …), and what it holds is read from the counts it exports.
//   bash build/build.sh && node tests/e2e/storefront.mjs          (SHOP_SHOTS=<dir> writes a screenshot of each state)
import { fileURLToPath } from 'node:url';
import { serve, launch, checker } from '../../lib/runtime/tests/e2e/lib.mjs';

const { server, base } = await serve(fileURLToPath(new URL('../..', import.meta.url)));
const { check, failures } = checker();
const { browser, page, errors } = await launch();
await page.context().grantPermissions(['clipboard-read', 'clipboard-write']);
const shot = process.env.SHOP_SHOTS ?? '';

// what `probeX`/`probeY` count
const FIELD = 0, CHOICE = 1, ADD = 2, QTY = 3, PRODUCT = 4, CART = 5, CARTBTN = 6, LINEBTN = 7, FACE = 8, STATUS = 9, EXPORT = 10, GRIDK = 11, MOVE = 12;
const APPLY = 0, ORDER = 1, CLOSE = 2, EMPTY = 3;
// the choices of the table, in the order of the page: wood (oak, walnut, ash), width (160, 180, 200), legs (straight, folding), finish (oil, lacquer)
const OAK = 0, WALNUT = 1, ASH = 2, W160 = 3, W180 = 4, W200 = 5, STRAIGHT = 6, FOLDING = 7, OIL = 8, LACQUER = 9;

try {
  await page.setViewportSize({ width: 1400, height: 900 });
  await page.goto(`${base}/web/index.html`);
  await page.waitForFunction(() => window.__module?.exports?.productIndex, null, { timeout: 60000 });
  await page.waitForTimeout(600);
  const ex = (name, ...args) => page.evaluate(([n, a]) => window.__module.exports[n](...a), [name, args]);
  const box = () => page.locator('#gfx').boundingBox();
  const at = async (x, y) => { const b = await box(); return [b.x + x, b.y + y]; };
  const where = async (kind, n) => {
    const x = await ex('probeX', kind, n);
    return x < 0 ? null : at(x, await ex('probeY', kind, n));
  };
  const click = async (kind, n) => {
    const p = await where(kind, n);
    if (!p) throw new Error(`nothing to click: kind ${kind}, n ${n}`);
    await page.mouse.click(p[0], p[1]);
    await page.waitForTimeout(150);
  };
  const press = async (key) => { await page.keyboard.press(key); await page.waitForTimeout(100); };
  const type = async (text) => { await page.keyboard.type(text); await page.waitForTimeout(100); };
  const look = () => page.evaluate(() => {
    const c = document.getElementById('gfx');
    const d = c.getContext('2d').getImageData(0, 0, c.width, c.height).data;
    const colours = new Set();
    for (let i = 0; i < d.length; i += 4 * 17) colours.add((d[i] << 16) | (d[i + 1] << 8) | d[i + 2]);
    return colours.size;
  });
  const snap = async (name) => { if (shot) await page.screenshot({ path: `${shot}/shop-${name}.png` }); };
  const chosen = async () => [await ex('chosenIndex', 0), await ex('chosenIndex', 1), await ex('chosenIndex', 2), await ex('chosenIndex', 3)];

  // ── the product ────────────────────────────────────────────────────────────
  check('the dining table is on show, with the first choice of every option', (await ex('productIndex')) === 0 && JSON.stringify(await chosen()) === '[0,0,0,0]', JSON.stringify(await chosen()));
  check('the page is painted', (await look()) > 8);
  check('and it is the base price: 899 EUR', (await ex('priceCents')) === 89900, String(await ex('priceCents')));
  await snap('table');
  await click(CHOICE, WALNUT);
  check('a choice is chosen, and the price follows: walnut adds 300 EUR', (await chosen())[0] === 1 && (await ex('priceCents')) === 119900, `${JSON.stringify(await chosen())} ${await ex('priceCents')}`);
  await click(CHOICE, LACQUER);
  check('walnut is oiled: lacquer is refused and the finish stays', (await chosen())[3] === 0 && (await ex('priceCents')) === 119900);
  await click(CHOICE, OAK); await click(CHOICE, FOLDING); await click(CHOICE, W200);
  check('folding legs do not carry the widest top: 200 cm is refused', (await chosen())[1] === 0 && (await chosen())[2] === 1 && (await ex('valid')), JSON.stringify(await chosen()));
  await snap('table-folding');
  await click(CHOICE, W180); await click(CHOICE, LACQUER);
  check('what is allowed goes on: 180 cm, lacquer, and the price is the sum of the surcharges', JSON.stringify(await chosen()) === '[0,1,1,1]' && (await ex('priceCents')) === 89900 + 15000 + 9000 + 6000, `${JSON.stringify(await chosen())} ${await ex('priceCents')}`);
  check('every configuration that was reached is one that can be bought', await ex('valid'));

  // ── the cart ───────────────────────────────────────────────────────────────
  await click(QTY, 1); await click(QTY, 1);
  check('the quantity goes up to three', (await ex('quantity')) === 3, String(await ex('quantity')));
  await click(ADD, 0);
  check('adding puts three of the configuration in the cart as one line, and opens the cart', (await ex('cartLines')) === 1 && (await ex('cartUnits')) === 3 && (await ex('cartOpen')) && (await ex('quantity')) === 1,
    `${await ex('cartLines')} lines, ${await ex('cartUnits')} pieces`);
  check('the subtotal is three times the price', (await ex('subtotalCents')) === 3 * 119900, String(await ex('subtotalCents')));
  await snap('cart');
  await click(LINEBTN, 1);
  check('the plus of the line makes it four', (await ex('cartUnits')) === 4, String(await ex('cartUnits')));
  await click(LINEBTN, 0);
  check('and the minus brings it back to three', (await ex('cartUnits')) === 3, String(await ex('cartUnits')));
  await click(FIELD, 0);
  await type('nope');
  await press('Enter');
  check('an unknown code is not applied', (await ex('discountCents')) === 0 && (await ex('codeLength')) === 4);
  for (let i = 0; i < 4; i++) await press('Backspace');
  await type('welcome10');
  await press('Enter');
  check('a known code is applied with Enter: ten percent off the subtotal', (await ex('discountCents')) === Math.round(3 * 119900 / 10), String(await ex('discountCents')));
  await page.keyboard.press('Control+a'); await page.keyboard.press('Control+c'); await page.waitForTimeout(250);
  check('Ctrl+A and Ctrl+C put the code on the clipboard', (await page.evaluate(() => navigator.clipboard.readText())) === 'welcome10', JSON.stringify(await page.evaluate(() => navigator.clipboard.readText())));
  await snap('cart-code');
  await click(CARTBTN, ORDER);
  check('placing the order makes one more order (the shop has a history of 120) with the total of the cart, and empties and closes it', (await ex('orders')) === 121 && (await ex('cartLines')) === 0 && !(await ex('cartOpen')) && (await ex('lastOrderCents')) > 0,
    `${await ex('orders')} orders, total ${await ex('lastOrderCents')}`);
  await snap('ordered');

  // ── the cockpit ────────────────────────────────────────────────────────────
  const ordersBefore = await ex('orders');
  await click(FACE, 1);
  check('the cockpit shows the orders of the shop, with the one that was just placed', (await ex('mode')) === 1 && (await ex('rowsShown')) === ordersBefore && ordersBefore === 121, `${await ex('mode')} ${await ex('rowsShown')} of ${ordersBefore}`);
  await snap('cockpit');
  await click(STATUS, 0);   // all
  const PAID = 1, DELIVERED = 3;
  await click(STATUS, 4);   // delivered: all, placed, paid, fulfilled, delivered …
  check('a status chip keeps the orders of that status', (await ex('rowsShown')) === (await ex('ordersIn', DELIVERED)) && (await ex('rowsShown')) > 0 && (await ex('rowsShown')) < 121, `${await ex('rowsShown')} vs ${await ex('ordersIn', DELIVERED)}`);
  await click(STATUS, 0);
  check('"All" brings them all back', (await ex('rowsShown')) === 121);
  const [file] = await Promise.all([page.waitForEvent('download'), click(EXPORT, 0)]);
  const csv = (await import('node:fs')).readFileSync(await file.path(), 'utf8');
  check('Export CSV hands the person orders.csv', file.suggestedFilename() === 'orders.csv', file.suggestedFilename());
  check('with the header and a record for each order of the list', csv.startsWith('Order,Status,Lines,Pieces,Discount cents,Shipping cents,Total cents\r\n') && csv.split('\r\n').length === 123, String(csv.split('\r\n').length));
  const [gx, gy] = [await ex('probeX', GRIDK, 0), await ex('probeY', GRIDK, 0)];
  const header = async (col) => { const b = await box(); await page.mouse.click(b.x + gx + 160 + col * 130 + 65, b.y + gy + 16); await page.waitForTimeout(150); };
  await header(3);
  check('a press on the header of a column sorts by it, up', (await ex('sortColumn')) === 3 && (await ex('sortUp')));
  await header(3);
  check('and again, down', (await ex('sortColumn')) === 3 && !(await ex('sortUp')));
  await header(3);
  check('and a third time takes the sort away', (await ex('sortColumn')) === -1);
  await click(STATUS, 1);   // placed
  const cell = async (row) => { const b = await box(); await page.mouse.click(b.x + gx + 20, b.y + gy + 32 + row * 28 + 14); await page.waitForTimeout(150); };
  await cell(0);
  check('a press on a row selects the order (it is placed)', (await ex('selectedStatus')) === 0, String(await ex('selectedStatus')));
  const placedBefore = await ex('ordersIn', 0);
  await click(MOVE, 0);
  check('the first move of a placed order is to pay it: it is paid, and has left the list of the placed ones', (await ex('ordersIn', PAID)) > 0 && (await ex('ordersIn', 0)) === placedBefore - 1 && (await ex('rowsShown')) === placedBefore - 1, `${await ex('ordersIn', 0)} placed, ${await ex('rowsShown')} shown`);
  await snap('cockpit-selected');
  await click(FACE, 0);
  check('the shop again', (await ex('mode')) === 0 && (await ex('probeX', ADD, 0)) >= 0);

  // ── another product, and a phone ──────────────────────────────────────────
  await click(PRODUCT, 1);
  check('the chair is another product, with its own options and price', (await ex('productIndex')) === 1 && (await ex('priceCents')) === 19900, `${await ex('productIndex')} ${await ex('priceCents')}`);
  await snap('chair');
  await page.setViewportSize({ width: 390, height: 800 });
  await page.waitForTimeout(500);
  check('the page is painted on a phone, and its buttons are there', (await look()) > 8 && (await ex('probeX', ADD, 0)) >= 0);
  await snap('phone');
  check('no errors in the page console', errors.length === 0, errors.join(' | '));
} finally { await browser.close(); server.close(); }
const failed = failures();
console.log(failed ? `\n${failed} check(s) failed` : '');
process.exit(failed ? 1 : 0);
