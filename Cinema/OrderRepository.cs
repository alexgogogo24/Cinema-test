using System.Threading.Tasks;
using Cinema.Shared;

namespace Cinema
{
    public static class OrderRepository
    {
        public static Task<CreateOrderResponse> CreateAsync(CreateOrderRequest req)
            => ApiClient.PostAsync<CreateOrderResponse>("api/orders", req);
    }
}