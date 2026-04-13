window.TickerHub = (function () {
    let connection;

    function ensureConnection() {
        if (!connection) {
            connection = new signalR.HubConnectionBuilder()
                .withUrl('/hubs/ticker')
                .withAutomaticReconnect()
                .build();
        }
        return connection;
    }

    async function init(dotnetRef) {
        const conn = ensureConnection();
        conn.on('ReceivePriceTick', (tick) => {
            if (dotnetRef) {
                dotnetRef.invokeMethodAsync('OnTickReceived', tick);
            }
        });
        if (conn.state === 'Disconnected') {
            await conn.start();
        }
    }

    async function invoke(method, ...args) {
        const conn = ensureConnection();
        if (conn.state === 'Disconnected') {
            await conn.start();
        }
        // Blazor passes params as a single array argument; flatten if needed
        if (args.length === 1 && Array.isArray(args[0])) {
            args = args[0];
        }
        await conn.invoke(method, ...args);
    }

    async function invokeReturn(method, ...args) {
        const conn = ensureConnection();
        if (conn.state === 'Disconnected') {
            await conn.start();
        }
        if (args.length === 1 && Array.isArray(args[0])) {
            args = args[0];
        }
        return await conn.invoke(method, ...args);
    }

    return { init, invoke, invokeReturn };
})();
