const historyPage = document.getElementById("supply-history");
const supplyList = document.getElementById("supply-list");
const progress = document.getElementById("supply-progress");
const salesStatus = document.getElementById("supply-sales-status");
const refresh = document.getElementById("refresh-supply-history");
const money = new Intl.NumberFormat("ru-RU", { style: "currency", currency: "RUB" });
const date = new Intl.DateTimeFormat("ru-RU", { timeZone: "Europe/Moscow" });
const statuses = ["", "Не запланирована", "Запланирована", "Отгрузка разрешена",
    "На приёмке", "Принята", "Отгружена на воротах"];
const columns = ["Артикул", "Размер", "Баркод", "В поставке", "Принято", "Продажи", "Возвраты", "К получению"];

const delay = milliseconds => new Promise(resolve => setTimeout(resolve, milliseconds));

function element(tag, value, className) {
    const node = document.createElement(tag);
    if (value != null) node.textContent = value;
    if (className) node.className = className;
    return node;
}

async function load(url, status) {
    for (let attempt = 0; ; attempt++) {
        const response = await fetch(url, { headers: { Accept: "application/json" } });
        if (response.redirected) throw new Error("Сессия истекла. Войдите в портал повторно.");
        if (response.ok) return response.json();

        const error = await response.json().catch(() => ({}));
        if (response.status === 429 && attempt < 2) {
            const seconds = Number(response.headers.get("Retry-After")) || 60;
            if (seconds <= 60) {
                status(`Лимит WB. Повтор через ${seconds} сек.`);
                await delay(seconds * 1000);
                continue;
            }
        }

        const failure = new Error(error.message || "Не удалось загрузить данные.");
        failure.status = response.status;
        throw failure;
    }
}

function createSupply(supply) {
    const preorder = supply.supplyId == null;
    const id = supply.supplyId ?? supply.preorderId;
    const record = element("details", null, "supply-record");
    const summary = element("summary");
    const heading = element("span", null, "supply-heading");
    const timestamp = supply.factDate ?? supply.supplyDate ?? supply.createDate;
    const totals = element("span", "Состав загружается…", "supply-totals text-muted");
    const body = element("div", null, "pb-3");
    heading.append(
        element("strong", preorder ? `Заказ №${id}` : `Поставка №${id}`),
        element("span", timestamp ? date.format(new Date(timestamp)) : "—"),
        element("span", statuses[supply.statusId] || "Статус неизвестен", "text-muted"),
        totals
    );
    summary.append(heading);
    record.append(summary, body);
    supplyList.append(record);
    return { id, preorder, totals, body };
}

function renderGoods(record, salesBySupply) {
    const saleRows = recordsForSupply(record, salesBySupply);
    const matches = new Map(saleRows.map(row => [JSON.stringify([row.nmId, row.barcode]), row]));
    const used = new Set();
    const table = element("table", null, "table table-sm align-middle mb-0");
    table.setAttribute("aria-label", `Состав поставки ${record.id}`);
    const header = table.createTHead().insertRow();
    for (const column of columns) {
        const cell = element("th", column);
        cell.scope = "col";
        header.append(cell);
    }

    const body = table.createTBody();
    const addRow = values => {
        const row = body.insertRow();
        for (const value of values) row.append(element("td", value));
    };
    const goods = new Map();
    for (const item of record.goods) {
        const key = JSON.stringify([item.nmId, item.barcode?.trim() ?? ""]);
        const existing = goods.get(key);
        if (existing) {
            existing.quantity += item.quantity;
            if (item.acceptedQuantity != null)
                existing.acceptedQuantity = (existing.acceptedQuantity ?? 0) + item.acceptedQuantity;
        } else {
            goods.set(key, { ...item });
        }
    }

    for (const [key, item] of goods) {
        const sale = matches.get(key);
        if (sale) used.add(key);
        const article = item.vendorCode || String(item.nmId);
        addRow([article, item.techSize || "—", item.barcode || "—", item.quantity, item.acceptedQuantity ?? "—",
            sale?.sold ?? "—", sale?.returned ?? "—",
            sale ? money.format(sale.forPay) : "—"]);
        if (item.nmId > 0) {
            const link = element("a", article);
            link.href = `https://www.wildberries.ru/catalog/${item.nmId}/detail.aspx`;
            body.lastElementChild.firstElementChild.replaceChildren(link);
        }
    }

    for (const [key, sale] of matches) {
        if (used.has(key)) continue;
        addRow([`${sale.nmId} (в продажах)`, "—", sale.barcode || "—", "—", "—",
            sale.sold, sale.returned, money.format(sale.forPay)]);
    }

    const scroll = element("div", null, "table-responsive");
    scroll.append(table);
    record.body.replaceChildren(body.rows.length ? scroll : element("p", "В поставке нет товаров.", "small text-muted"));
}

function recordsForSupply(record, salesBySupply) {
    return record.preorder ? [] : salesBySupply?.get(record.id) ?? [];
}

function updateTotals(record, salesBySupply) {
    const saleRows = recordsForSupply(record, salesBySupply);
    const supply = record.goods
        ? `${record.goods.reduce((sum, item) => sum + item.quantity, 0)} шт. в поставке`
        : record.failed ? "Состав не загружен" : "Состав загружается…";
    if (!saleRows.length) {
        record.totals.textContent = `${supply} · продажи — · к получению —`;
        return;
    }

    const total = saleRows.reduce((sum, sale) => ({
        sold: sum.sold + sale.sold,
        returned: sum.returned + sale.returned,
        forPay: sum.forPay + sale.forPay
    }), { sold: 0, returned: 0, forPay: 0 });
    record.totals.textContent = `${supply} · ${total.sold} продано · ${total.returned} возвратов · к получению ${money.format(total.forPay)}`;
}

async function loadHistory() {
    refresh.disabled = true;
    supplyList.replaceChildren();
    progress.textContent = "Загружаем поставки WB…";
    salesStatus.textContent = "";
    let salesBySupply;
    try {
        const supplies = await load(historyPage.dataset.listUrl, message => { progress.textContent = message; });
        if (!supplies.length) {
            progress.textContent = "В WB пока нет поставок.";
            return;
        }

        const records = supplies.map(createSupply);
        salesStatus.textContent = "Сверяем продажи с базой…";
        const salesTask = load(historyPage.dataset.salesUrl, message => { salesStatus.textContent = message; })
            .then(rows => {
                salesBySupply = new Map();
                for (const row of rows) {
                    if (!salesBySupply.has(row.supplyId)) salesBySupply.set(row.supplyId, []);
                    salesBySupply.get(row.supplyId).push(row);
                }
                for (const record of records) {
                    if (record.goods) renderGoods(record, salesBySupply);
                    updateTotals(record, salesBySupply);
                }
                salesStatus.textContent = rows.length
                    ? "Показаны продажи, которые удалось связать с поставками."
                    : "В текущей статистике WB нет продаж из базы с номером поставки.";
            })
            .catch(error => { salesStatus.textContent = error.message; });

        let failed = 0;
        for (const [index, record] of records.entries()) {
            progress.textContent = `Загружаем составы: ${index + 1} из ${records.length}`;
            const url = new URL(historyPage.dataset.goodsUrl, location.href);
            url.search = new URLSearchParams({ id: record.id, preorder: record.preorder });
            try {
                record.goods = await load(url, message => { progress.textContent = message; });
                renderGoods(record, salesBySupply);
            } catch (error) {
                failed++;
                record.failed = true;
                record.body.textContent = error.message;
                if ([401, 403, 429, 502].includes(error.status)) {
                    for (const pending of records.slice(index)) {
                        pending.failed = true;
                        pending.body.textContent = error.message;
                        updateTotals(pending, salesBySupply);
                    }
                    failed += records.length - index - 1;
                    break;
                }
            }
            updateTotals(record, salesBySupply);
            if (index < records.length - 1) await delay(2000);
        }
        progress.textContent = failed
            ? `Поставок: ${records.length} · состав недоступен для ${failed}`
            : `Поставок: ${records.length}`;
        await salesTask;
    } catch (error) {
        progress.textContent = error.message;
    } finally {
        refresh.disabled = false;
    }
}

refresh.addEventListener("click", loadHistory);
loadHistory();
