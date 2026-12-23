
(() => {
    "use strict";

    // ==========================================
    // NOYA ORDER ANALYTICS
    // Complete chart + summary implementation
    // ==========================================

    const dataElement = document.getElementById("noyaOrderAnalyticsData");
    const svg = document.getElementById("noyaOrderChart");

    if (!dataElement || !svg) {
        console.warn("NOYA Analytics: Required chart elements not found.");
        return;
    }

    const grid = document.getElementById("noyaChartGrid");
    const areas = document.getElementById("noyaChartAreas");
    const lines = document.getElementById("noyaChartLines");
    const nodes = document.getElementById("noyaChartNodes");
    const labels = document.getElementById("noyaChartLabels");

    const tooltip = document.getElementById("noyaChartTooltip");
    const empty = document.getElementById("noyaChartEmpty");
    const period = document.getElementById("noyaAnalyticsPeriod");
    const chartDescription = document.getElementById("noyaAnalyticsChartDescription");

    const summaryElements = {
        monthly: document.getElementById("noyaMonthlyValue"),
        total: document.getElementById("noyaTotalValue"),
        pending: document.getElementById("noyaPendingValue"),
        completed: document.getElementById("noyaCompletedValue")
    };

    if (!grid || !areas || !lines || !nodes || !labels ||
        !tooltip || !empty || !period) {
        console.error("NOYA Analytics: One or more chart layers are missing.");
        return;
    }

    // ==========================================
    // CONFIGURATION
    // ==========================================

    const chart = {
        width: 1000,
        height: 340,
        left: 58,
        right: 25,
        top: 24,
        bottom: 42
    };

    const plotWidth =
        chart.width - chart.left - chart.right;

    const plotHeight =
        chart.height - chart.top - chart.bottom;

    const NS = "http://www.w3.org/2000/svg";

    const series = [
        {
            key: "orders",
            label: "Orders",
            color: "#25A9E0",
            gradient: "monthlyGradient"
        },
        {
            key: "pendingOrders",
            label: "Pending Orders",
            color: "#F59E0B",
            gradient: null
        },
        {
            key: "completedOrders",
            label: "Completed Orders",
            color: "#16B978",
            gradient: null
        }
    ];

    // ==========================================
    // READ AND NORMALIZE DATA
    // ==========================================

    function getProperty(item, camel, pascal) {
        return item?.[camel] ?? item?.[pascal] ?? null;
    }

    function toCount(value) {
        const number = Number(value ?? 0);

        return Number.isFinite(number)
            ? Math.max(0, number)
            : 0;
    }

    function normalizeItem(item) {
        return {
            label: String(
                getProperty(item, "label", "Label") ?? ""
            ),
            periodStart: String(
                getProperty(item, "periodStart", "PeriodStart") ?? ""
            ),
            orders: toCount(
                getProperty(item, "orders", "Orders")
            ),
            pendingOrders: toCount(
                getProperty(item, "pendingOrders", "PendingOrders")
            ),
            completedOrders: toCount(
                getProperty(item, "completedOrders", "CompletedOrders")
            )
        };
    }

    let analyticsData;

    try {
        analyticsData = JSON.parse(dataElement.textContent || "{}");

        if (!analyticsData || typeof analyticsData !== "object") {
            console.error("Analytics data must be an object.", analyticsData);
            return;
        }
    } catch (error) {
        console.error("Unable to parse analytics JSON:", error);
        return;
    }

    const allData = {
        daily: analyticsData.daily ?? analyticsData.Daily ?? [],
        monthly: analyticsData.monthly ?? analyticsData.Monthly ?? [],
        sixMonths: analyticsData.sixMonths ?? analyticsData.SixMonths ?? [],
        yearly: analyticsData.yearly ?? analyticsData.Yearly ?? []
    };

    Object.keys(allData).forEach(key => {
        allData[key] = allData[key]
            .map(normalizeItem)
            .filter(item => item.label && item.periodStart)
            .sort((a, b) =>
                new Date(a.periodStart) - new Date(b.periodStart));
    });

    const rawSummary = analyticsData.summary ?? analyticsData.Summary ?? {};
    const summaryData = {
        monthly: toCount(getProperty(rawSummary, "currentMonthOrders", "CurrentMonthOrders")),
        total: toCount(getProperty(rawSummary, "allTimeTotalOrders", "AllTimeTotalOrders")),
        pending: toCount(getProperty(rawSummary, "currentPendingOrders", "CurrentPendingOrders")),
        completed: toCount(getProperty(rawSummary, "currentCompletedOrders", "CurrentCompletedOrders"))
    };

    // ==========================================
    // SUMMARY CALCULATION
    // ==========================================

    function calculateSummary() {
        return summaryData;
    }

    function formatNumber(value) {
        return toCount(value).toLocaleString("en-US");
    }

    function updateSummary() {
        const summary = calculateSummary();

        if (summaryElements.monthly) {
            summaryElements.monthly.textContent =
                formatNumber(summary.monthly);
        }

        if (summaryElements.total) {
            summaryElements.total.textContent =
                formatNumber(summary.total);
        }

        if (summaryElements.pending) {
            summaryElements.pending.textContent =
                formatNumber(summary.pending);
        }

        if (summaryElements.completed) {
            summaryElements.completed.textContent =
                formatNumber(summary.completed);
        }

        console.log("NOYA Current Summary:", summary);
    }

    // ==========================================
    // SVG HELPERS
    // ==========================================

    function createSvgElement(name, attributes = {}) {
        const element = document.createElementNS(NS, name);

        Object.entries(attributes).forEach(([key, value]) => {
            element.setAttribute(key, String(value));
        });

        return element;
    }

    function clearChart() {
        [grid, areas, lines, nodes, labels].forEach(element => {
            element.replaceChildren();
        });

        tooltip.hidden = true;
    }

    function getMaxValue(data) {
        const maximum = Math.max(
            0,
            ...data.flatMap(item =>
                series.map(s => item[s.key])
            )
        );

        if (maximum <= 0) return 4;

        // Rounded axis maximum.
        const step = Math.max(1, Math.ceil(maximum / 4));

        return step * 4;
    }

    function getPoints(data, key, maxValue) {
        return data.map((item, index) => {
            const x = data.length === 1
                ? chart.left + plotWidth / 2
                : chart.left +
                (index / (data.length - 1)) * plotWidth;

            const value = toCount(item[key]);

            const y = chart.top +
                plotHeight -
                (value / maxValue) * plotHeight;

            return {
                x,
                y,
                value,
                label: item.label,
                index
            };
        });
    }

    // ==========================================
    // NON-NEGATIVE SMOOTH CURVE
    // Prevents negative overshooting.
    // ==========================================

    function createSmoothPath(points) {
        if (!points.length) return "";

        if (points.length === 1) {
            return `M ${points[0].x} ${points[0].y}`;
        }

        let path =
            `M ${points[0].x} ${points[0].y}`;

        for (let i = 0; i < points.length - 1; i++) {
            const current = points[i];
            const next = points[i + 1];

            const previous = points[i - 1] || current;
            const following = points[i + 2] || next;

            const deltaY = next.y - current.y;

            const minY = Math.min(current.y, next.y);
            const maxY = Math.max(current.y, next.y);

            const tension = 0.16;

            const rawCp1y =
                current.y +
                (next.y - previous.y) * tension;

            const rawCp2y =
                next.y -
                (following.y - current.y) * tension;

            // Clamp control points between the endpoints.
            const cp1y = Math.max(
                minY,
                Math.min(maxY, rawCp1y)
            );

            const cp2y = Math.max(
                minY,
                Math.min(maxY, rawCp2y)
            );

            const cp1x =
                current.x + (next.x - previous.x) * tension;

            const cp2x =
                next.x - (following.x - current.x) * tension;

            // Flat segments remain exactly flat.
            const safeCp1y = deltaY === 0 ? current.y : cp1y;
            const safeCp2y = deltaY === 0 ? next.y : cp2y;

            path +=
                ` C ${cp1x} ${safeCp1y},` +
                ` ${cp2x} ${safeCp2y},` +
                ` ${next.x} ${next.y}`;
        }

        return path;
    }

    // ==========================================
    // GRID AND AXIS
    // ==========================================

    function drawGrid(maxValue, data) {
        const steps = 4;

        for (let i = 0; i <= steps; i++) {
            const value = maxValue * (i / steps);

            const y =
                chart.top + plotHeight -
                (i / steps) * plotHeight;

            grid.appendChild(
                createSvgElement("line", {
                    x1: chart.left,
                    y1: y,
                    x2: chart.width - chart.right,
                    y2: y,
                    class: "chart-grid-line"
                })
            );

            const text = createSvgElement("text", {
                x: chart.left - 12,
                y: y + 4,
                "text-anchor": "end",
                class: "chart-axis-label"
            });

            text.textContent = formatNumber(Math.round(value));

            labels.appendChild(text);
        }

        const labelStep = Math.max(1, Math.ceil(data.length / 7));

        data.forEach((item, index) => {
            if (index !== 0 && index % labelStep !== 0 && index !== data.length - 1)
                return;

            const x = data.length === 1
                ? chart.left + plotWidth / 2
                : chart.left +
                (index / (data.length - 1)) * plotWidth;

            const text = createSvgElement("text", {
                x,
                y: chart.height - 12,
                "text-anchor": "middle",
                class: "chart-axis-label"
            });

            text.textContent = item.label;
            labels.appendChild(text);
        });
    }

    // ==========================================
    // TOOLTIP
    // ==========================================

    function showTooltip(event, item) {
        const wrapper = svg.parentElement;

        if (!wrapper) return;

        const wrapperRect = wrapper.getBoundingClientRect();
        const chartRect = svg.getBoundingClientRect();

        const pointX = Number(
            event.currentTarget.getAttribute("cx")
        );

        const pointY = Number(
            event.currentTarget.getAttribute("cy")
        );

        const x =
            pointX * chartRect.width / chart.width +
            chartRect.left - wrapperRect.left;

        const y =
            pointY * chartRect.height / chart.height +
            chartRect.top - wrapperRect.top;

        tooltip.replaceChildren();

        const heading = document.createElement("strong");
        heading.textContent = item.label;

        tooltip.appendChild(heading);

        series.forEach(s => {
            const row = document.createElement("div");
            row.className = "noya-tooltip-row";

            const name = document.createElement("span");
            name.textContent = s.label;
            name.style.color = s.color;

            const value = document.createElement("strong");
            value.textContent = formatNumber(item[s.key]);

            row.append(name, value);
            tooltip.appendChild(row);
        });

        tooltip.hidden = false;

        // Measure actual tooltip size.
        const tooltipWidth = tooltip.offsetWidth;
        const tooltipHeight = tooltip.offsetHeight;

        const padding = 8;
        const halfWidth = tooltipWidth / 2;

        // Keep tooltip inside horizontal boundaries.
        const left = Math.max(
            halfWidth + padding,
            Math.min(
                x,
                wrapperRect.width - halfWidth - padding
            )
        );

        // Prefer above the selected point.
        // If insufficient space, show below it.
        let top = y - tooltipHeight - 14;

        if (top < padding) {
            top = y + 14;
        }

        // Keep tooltip inside vertical boundaries.
        top = Math.max(
            padding,
            Math.min(
                top,
                wrapperRect.height - tooltipHeight - padding
            )
        );

        tooltip.style.left = `${left}px`;
        tooltip.style.top = `${top}px`;
    }

    function hideTooltip() {
        tooltip.hidden = true;
    }

    // ==========================================
    // DRAW SERIES
    // ==========================================

    function drawSeries(data, maxValue) {
        series.forEach((s, seriesIndex) => {
            const points = getPoints(data, s.key, maxValue);

            if (!points.length) return;

            const pathData = createSmoothPath(points);

            // Gradient area for primary series.
            if (s.gradient) {
                const first = points[0];
                const last = points[points.length - 1];

                const bottomY = chart.top + plotHeight;

                const areaPath =
                    `${pathData} ` +
                    `L ${last.x} ${bottomY} ` +
                    `L ${first.x} ${bottomY} Z`;

                areas.appendChild(
                    createSvgElement("path", {
                        d: areaPath,
                        fill: `url(#${s.gradient})`,
                        class: "chart-area"
                    })
                );
            }

            // Main curve.
            lines.appendChild(
                createSvgElement("path", {
                    d: pathData,
                    stroke: s.color,
                    class: "chart-line"
                })
            );

            points.forEach(point => {
                const item = data[point.index];

                // Slight horizontal offset makes overlapping
                // series nodes independently visible.
                const nodeX =
                    point.x + (seriesIndex - 1.5) * 4;

                const circle = createSvgElement("circle", {
                    cx: nodeX,
                    cy: point.y,
                    r: 5,
                    fill: s.color,
                    class: "chart-node",
                    tabindex: "0",
                    role: "button",
                    "aria-label":
                        `${s.label}: ${formatNumber(point.value)}, ` +
                        `${point.label}`
                });

                const title = createSvgElement("title");

                title.textContent =
                    `${s.label}: ${formatNumber(point.value)} ` +
                    `(${point.label})`;

                circle.appendChild(title);

                circle.addEventListener("mouseenter", event => {
                    showTooltip(event, item);
                });

                circle.addEventListener("mouseleave", hideTooltip);

                circle.addEventListener("focus", event => {
                    showTooltip(event, item);
                });

                circle.addEventListener("blur", hideTooltip);

                nodes.appendChild(circle);
            });
        });
    }

    // ==========================================
    // EMPTY STATE
    // ==========================================

    function showEmptyState() {
        svg.hidden = true;
        empty.hidden = false;
        hideTooltip();
    }

    // ==========================================
    // MAIN RENDER
    // ==========================================

    function render() {
        clearChart();

        // Summary must NOT depend on selected chart period.
        updateSummary();

        const descriptions = {
            daily: "Daily order distribution",
            monthly: "Monthly order distribution",
            sixMonths: "Monthly order distribution (last 6 months)",
            yearly: "Yearly order distribution"
        };

        if (chartDescription) {
            chartDescription.textContent =
                descriptions[period.value] ?? descriptions.daily;
        }

        const data = allData[period.value] ?? allData.daily;

        if (!data.length) {
            showEmptyState();
            return;
        }

        svg.hidden = false;
        empty.hidden = true;

        svg.setAttribute(
            "viewBox",
            `0 0 ${chart.width} ${chart.height}`
        );

        svg.setAttribute("preserveAspectRatio", "none");

        const maxValue = getMaxValue(data);

        drawGrid(maxValue, data);
        drawSeries(data, maxValue);
    }

    // ==========================================
    // EVENTS
    // ==========================================

    period.addEventListener("change", render);

    window.addEventListener("resize", hideTooltip);

    // ==========================================
    // INITIALIZE
    // ==========================================

    updateSummary();
    render();

})();
