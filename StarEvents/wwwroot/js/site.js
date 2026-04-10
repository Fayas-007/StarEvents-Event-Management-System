window.addEventListener('DOMContentLoaded', () => {

    // --------------------------
    // Success alert fade & remove
    // --------------------------
    const alert = document.getElementById('successAlert');
    if (alert) {
        setTimeout(() => {
            alert.classList.add('fade');
            alert.classList.remove('show');
            setTimeout(() => alert.remove(), 500);
        }, 4000);
    }

    // --------------------------
    // Auto-close Bootstrap alerts
    // --------------------------
    setTimeout(() => {
        const successAlert = document.querySelector('.alert-success');
        if (successAlert) {
            successAlert.classList.add('fade');
            successAlert.classList.remove('show');
            const bsAlert = bootstrap.Alert.getOrCreateInstance(successAlert);
            bsAlert.close();
        }

        const errorAlert = document.querySelector('.alert-danger');
        if (errorAlert) {
            const bsAlertErr = bootstrap.Alert.getOrCreateInstance(errorAlert);
            bsAlertErr.close();
        }
    }, 4000);

    // --------------------------
    // Payment drawer
    // --------------------------
    const payNowBtn = document.getElementById('payNowBtn');
    if (payNowBtn) {
        const drawer = document.getElementById('paymentDrawer');
        const cancelBtn = document.getElementById('cancelDrawer');
        const confirmBtn = document.getElementById('confirmDrawer');
        const overlay = document.getElementById('drawerOverlay');
        const mainContent = document.getElementById('mainContent');
        const paymentForm = document.getElementById('paymentForm');
        const errorMsg = document.getElementById('paymentErrorMsg');
        const errorText = document.getElementById('paymentErrorText');

        function showPaymentError(message) {
            errorText.innerText = message;
            errorMsg.classList.remove('d-none');
        }

        function hidePaymentError() {
            errorMsg.classList.add('d-none');
            errorText.innerText = '';
        }

        payNowBtn.addEventListener('click', () => {
            hidePaymentError();

            const savedCardSelect = paymentForm.querySelector('select[name="SavedCardId"]');
            const cardNumber = paymentForm.querySelector('input[name="CardNumber"]').value.trim();
            const cardName = paymentForm.querySelector('input[name="CardName"]').value.trim();
            const expiry = paymentForm.querySelector('input[name="Expiry"]').value.trim();
            const cvv = paymentForm.querySelector('input[name="CVV"]').value.trim();

            const savedCardSelected = savedCardSelect && savedCardSelect.value !== '';
            const newCardFilled = cardNumber && cardName && expiry && cvv;

            if (!savedCardSelected && !newCardFilled) {
                showPaymentError("Please select a saved card or fill in your card details before proceeding.");
                return;
            }

            drawer.classList.add('show-drawer');
            overlay.classList.add('show-overlay');
            mainContent.classList.add('blurred');
        });

        cancelBtn.addEventListener('click', () => {
            drawer.classList.remove('show-drawer');
            overlay.classList.remove('show-overlay');
            mainContent.classList.remove('blurred');
        });

        confirmBtn.addEventListener('click', () => {
            paymentForm.submit();
        });

        overlay.addEventListener('click', () => {
            drawer.classList.remove('show-drawer');
            overlay.classList.remove('show-overlay');
            mainContent.classList.remove('blurred');
        });
    }

});

//Event organzier side print table 
function printTable(wrapperId = 'analyticsTableWrapper', title = 'Event Analytics Report') {
    const tableWrapper = document.getElementById(wrapperId);
    if (!tableWrapper) {
        alert("Table not found for printing!");
        return;
    }

    const table = tableWrapper.querySelector('table');

    const printWindow = window.open('', '', 'width=900,height=700');

    printWindow.document.write(`
        <html>
            <head>
                <title>${title}</title>
                <link rel="stylesheet" href="https://cdn.jsdelivr.net/npm/bootstrap@5.3.0/dist/css/bootstrap.min.css">
                <style>
                    body {
                        font-family: Arial, sans-serif;
                        margin: 30px;
                        line-height: 1.6;
                    }

                    h2 {
                        text-align: center;
                        margin-bottom: 40px;
                        font-size: 28px;
                        color: #007bff;
                        font-weight: bold;
                        text-transform: uppercase;
                    }

                    table {
                        width: 100%;
                        border-collapse: collapse;
                        margin-bottom: 20px;
                    }

                    th, td {
                        text-align: center;
                        padding: 12px 15px;
                        border: 1px solid #dee2e6;
                    }

                    thead th {
                        background-color: #343a40 !important;
                        color: #fff !important;
                        font-weight: bold;
                        font-size: 16px;
                        -webkit-print-color-adjust: exact;
                        print-color-adjust: exact;
                    }

                    tfoot tr th {
                        font-weight: bold;
                        background-color: #f8f9fa !important;
                        font-size: 15px;
                        -webkit-print-color-adjust: exact;
                        print-color-adjust: exact;
                    }

                    tr:nth-child(even) {
                        background-color: #f2f2f2;
                        -webkit-print-color-adjust: exact;
                        print-color-adjust: exact;
                    }

                    .btn, a {
                        display: none;
                    }
                </style>
            </head>
            <body>
                <h2>${title}</h2>
                ${table.outerHTML}
            </body>
        </html>
    `);

    printWindow.document.close();
    printWindow.focus();
    printWindow.print();
    printWindow.close();
}


//admin side dlete message boxes
document.addEventListener("DOMContentLoaded", function () {
    document.querySelectorAll(".btn-delete").forEach(button => {
        button.addEventListener("click", function () {
            const form = this.closest(".delete-form");

            Swal.fire({
                title: 'Delete User',
                text: "Do you want to soft-delete this user or force delete (ignores booked tickets)?",
                icon: 'warning',
                width: '25rem',
                showCancelButton: true,
                showDenyButton: true,
                confirmButtonText: 'Force Delete',
                denyButtonText: 'Soft Delete',
                cancelButtonText: 'Cancel',
                confirmButtonColor: '#d33',
                denyButtonColor: '#f39c12',
                cancelButtonColor: '#3085d6'
            }).then((result) => {
                if (result.isConfirmed) {
                    const input = document.createElement('input');
                    input.type = 'hidden';
                    input.name = 'deleteType';
                    input.value = 'force';
                    form.appendChild(input);
                    form.submit();
                } else if (result.isDenied) {
                    const input = document.createElement('input');
                    input.type = 'hidden';
                    input.name = 'deleteType';
                    input.value = 'soft';
                    form.appendChild(input);
                    form.submit();
                }
            });
        });
    });
});

// Print function for users
function printUserTable(wrapperId = 'userTableWrapper', title = 'Users Report') {
    const tableWrapper = document.getElementById(wrapperId);
    if (!tableWrapper) {
        alert("Table not found for printing!");
        return;
    }

    const table = tableWrapper.querySelector('table');

    // Clone the table to modify for print
    const printTable = table.cloneNode(true);

    // Add explicit "DELETED" label for inactive users
    printTable.querySelectorAll('tbody tr').forEach(row => {
        const statusCell = row.querySelector('td:nth-child(5)'); // Status column
        if (statusCell && statusCell.textContent.trim().toLowerCase() === "deleted") {
            row.classList.add('table-danger'); // Add red row background
            const deletedLabel = document.createElement('span');
            deletedLabel.textContent = ' [DELETED]';
            deletedLabel.style.color = 'red';
            deletedLabel.style.fontWeight = 'bold';
            // Append label to Name column
            row.querySelector('td').appendChild(deletedLabel);
        }
    });

    const printWindow = window.open('', '', 'width=900,height=700');

    printWindow.document.write(`
        <html>
            <head>
                <title>${title}</title>
                <link rel="stylesheet" href="https://cdn.jsdelivr.net/npm/bootstrap@5.3.0/dist/css/bootstrap.min.css">
                <style>
                    body { font-family: Arial, sans-serif; margin: 30px; line-height: 1.6; }
                    h2 { text-align: center; margin-bottom: 40px; font-size: 28px; color: #007bff; font-weight: bold; text-transform: uppercase; }
                    table { width: 100%; border-collapse: collapse; margin-bottom: 20px; }
                    th, td { text-align: center; padding: 12px 15px; border: 1px solid #dee2e6; }
                    thead th { background-color: #343a40 !important; color: #fff !important; font-weight: bold; font-size: 16px; -webkit-print-color-adjust: exact; print-color-adjust: exact; }
                    tr:nth-child(even) { background-color: #f2f2f2; -webkit-print-color-adjust: exact; print-color-adjust: exact; }
                    tr.table-danger { background-color: #f8d7da !important; color: #721c24 !important; -webkit-print-color-adjust: exact; print-color-adjust: exact; }
                    .btn, a { display: none; }
                    th:last-child, td:last-child { display: none; } /* Hide Actions column */
                </style>
            </head>
            <body>
                <h2>${title}</h2>
                ${printTable.outerHTML}
            </body>
        </html>
    `);

    printWindow.document.close();
    printWindow.focus();
    printWindow.print();
    printWindow.close();
}




// Print function for tickets
// Print function for tickets (styled like Users report)
function printTable(wrapperId = 'ticketTableWrapper', title = 'Tickets Report') {
    const tableWrapper = document.getElementById(wrapperId);
    if (!tableWrapper) {
        alert("Table not found for printing!");
        return;
    }

    const table = tableWrapper.querySelector('table');

    // Clone table to remove Actions column if exists
    const clonedTable = table.cloneNode(true);
    clonedTable.querySelectorAll('th:last-child, td:last-child').forEach(el => el.remove());

    const printWindow = window.open('', '', 'width=900,height=700');

    printWindow.document.write(`
        <html>
            <head>
                <title>${title}</title>
                <link rel="stylesheet" href="https://cdn.jsdelivr.net/npm/bootstrap@5.3.0/dist/css/bootstrap.min.css">
                <style>
                    body {
                        font-family: Arial, sans-serif;
                        margin: 30px;
                        line-height: 1.6;
                    }
                    h2 {
                        text-align: center;
                        margin-bottom: 40px;
                        font-size: 28px;
                        color: #007bff;
                        font-weight: bold;
                        text-transform: uppercase;
                    }
                    table {
                        width: 100%;
                        border-collapse: collapse;
                        margin-bottom: 20px;
                    }
                    th, td {
                        text-align: center;
                        padding: 12px 15px;
                        border: 1px solid #dee2e6;
                    }
                    thead th {
                        background-color: #343a40 !important;
                        color: #fff !important;
                        font-weight: bold;
                        font-size: 16px;
                        -webkit-print-color-adjust: exact;
                        print-color-adjust: exact;
                    }
                    tfoot tr th {
                        font-weight: bold;
                        background-color: #f8f9fa !important;
                        font-size: 15px;
                        -webkit-print-color-adjust: exact;
                        print-color-adjust: exact;
                    }
                    tr:nth-child(even) {
                        background-color: #f2f2f2;
                        -webkit-print-color-adjust: exact;
                        print-color-adjust: exact;
                    }
                    .btn, a { display: none; }
                </style>
            </head>
            <body>
                <h2>${title}</h2>
                ${clonedTable.outerHTML}
            </body>
        </html>
    `);

    printWindow.document.close();
    printWindow.focus();
    printWindow.print();
    printWindow.close();
}


// Print function for events 
function printEventTable(wrapperId = 'eventTableWrapper', title = 'Events Report') {
    const tableWrapper = document.getElementById(wrapperId);
    if (!tableWrapper) {
        alert("Table not found for printing!");
        return;
    }

    const table = tableWrapper.querySelector('table');

    // Clone the table to modify for print
    const printTable = table.cloneNode(true);

    // Add explicit "DELETED" label for deleted rows
    printTable.querySelectorAll('tbody tr').forEach(row => {
        if (row.classList.contains('table-danger')) {
            const deletedLabel = document.createElement('span');
            deletedLabel.textContent = ' [DELETED]';
            deletedLabel.style.color = 'red';
            deletedLabel.style.fontWeight = 'bold';
            // Append to the Title column
            row.querySelector('td').appendChild(deletedLabel);
        }
    });

    const printWindow = window.open('', '', 'width=900,height=700');

    printWindow.document.write(`
        <html>
            <head>
                <title>${title}</title>
                <link rel="stylesheet" href="https://cdn.jsdelivr.net/npm/bootstrap@5.3.0/dist/css/bootstrap.min.css">
                <style>
                    body { font-family: Arial, sans-serif; margin: 30px; line-height: 1.6; }
                    h2 { text-align: center; margin-bottom: 40px; font-size: 28px; color: #007bff; font-weight: bold; text-transform: uppercase; }
                    table { width: 100%; border-collapse: collapse; margin-bottom: 20px; }
                    th, td { text-align: center; padding: 12px 15px; border: 1px solid #dee2e6; }
                    thead th { background-color: #343a40 !important; color: #fff !important; font-weight: bold; font-size: 16px; -webkit-print-color-adjust: exact; print-color-adjust: exact; }
                    tr:nth-child(even) { background-color: #f2f2f2; -webkit-print-color-adjust: exact; print-color-adjust: exact; }
                    tr.table-danger { background-color: #f8d7da !important; color: #721c24 !important; -webkit-print-color-adjust: exact; print-color-adjust: exact; }
                    .btn, a { display: none; }
                    th:last-child, td:last-child { display: none; }
                </style>
            </head>
            <body>
                <h2>${title}</h2>
                ${printTable.outerHTML}
            </body>
        </html>
    `);

    printWindow.document.close();
    printWindow.focus();
    printWindow.print();
    printWindow.close();
}
