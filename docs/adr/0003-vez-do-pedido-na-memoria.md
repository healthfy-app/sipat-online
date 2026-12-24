# ADR 0003: a vez de cada pedido fica na memória do servidor

- **Situação:** aceito em 23/12/2026.
- **Onde:** `OrderTurns` e `AsaasPaymentGateway`, em `Tenancy.Infrastructure/Orders`.

## Contexto

Quem compra no site pode clicar duas vezes em "pagar", ou trocar a forma de pagamento com um pedido ainda no ar. O Asaas não recusa duas cobranças do mesmo pedido. Por isso, antes de cobrar, o servidor pergunta ao Asaas quais cobranças aquele pedido já tem, e só depois cria outra. As duas perguntas precisam acontecer uma de cada vez por pedido: é a "vez" do pedido.

Hoje a vez é um semáforo na memória do processo. A proposta era trocá-la por uma trava do banco (`pg_advisory_xact_lock` ou uma trava de sessão), que valeria para mais de um servidor.

## Decisão

1. **A vez continua na memória.** A trava do banco só vale enquanto a transação, ou a sessão, está aberta. Ela teria de ficar aberta durante as chamadas ao Asaas, que são até quatro numa cobrança nova, mais uma por cobrança desfeita, e podem levar até 20 segundos cada uma (`AsaasOptions.Timeout`). Uma lentidão do Asaas prenderia as conexões do banco que o portal inteiro usa.
2. **A vez termina quando a cobrança existe.** A linha digitável de um boleto pode demorar alguns segundos para sair, e o código do Pix é outra pergunta. As duas são lidas depois, fora da vez, e ninguém mais espera por elas.

## Quando rever

A produção tem uma API só. Com duas, dois cliques do mesmo pedido poderiam cair em servidores diferentes, e a memória de um não vê a do outro. Aí a vez vira uma linha no banco com prazo, gravada antes de chamar o Asaas e apagada depois, sem conexão presa no meio. Até lá, seria uma peça a mais sem nenhum ganho.

## O que já protege se a vez falhar

- A cobrança é procurada no Asaas pelo número do pedido antes de criar outra, então uma resposta perdida não vira uma segunda cobrança.
- O pedido guarda a cobrança com uma atualização condicional: a que chegou depois é desfeita no Asaas.
- Uma compra paga duas vezes soa o alarme (`IPaidTwiceAlarm`).
