using System.Net;
using System.Net.Http.Json;
using Randevu.Api;
using Randevu.Domain;

namespace Randevu.Tests;

public sealed class AppointmentApiTests : IDisposable
{
    private readonly ApiFactory _factory = new();
    private static readonly DateTime TenOClock = new(2030, 1, 7, 10, 0, 0);

    public void Dispose() => _factory.Dispose();

    private static async Task<BookRequest> HaircutAsync(HttpClient client, DateTime start)
    {
        var services = await client.GetFromJsonAsync<List<ServiceItem>>("api/services");
        var staff = await client.GetFromJsonAsync<List<StaffResponse>>("api/staff");
        return new BookRequest(staff![0].Id, services!.Single(s => s.DurationMinutes == 30).Id, start);
    }

    [Fact]
    public async Task Booking_requires_login()
    {
        var response = await _factory.CreateClient().PostAsJsonAsync("api/appointments", new BookRequest(1, 1, TenOClock));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Booked_slot_disappears_from_the_free_list()
    {
        var client = await _factory.CustomerAsync("a@test.local");
        var request = await HaircutAsync(client, TenOClock);
        var url = $"api/staff/{request.StaffId}/slots?serviceId={request.ServiceId}&date=2030-01-07";

        var before = await client.GetFromJsonAsync<List<SlotResponse>>(url);
        var response = await client.PostAsJsonAsync("api/appointments", request);
        var after = await client.GetFromJsonAsync<List<SlotResponse>>(url);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Contains(before!, s => s.Start == TenOClock);
        Assert.DoesNotContain(after!, s => s.Start < TenOClock.AddMinutes(30) && s.End > TenOClock);
    }

    [Fact]
    public async Task Simultaneous_requests_for_one_slot_create_one_appointment()
    {
        var clients = await Task.WhenAll(Enumerable.Range(0, 5).Select(i => _factory.CustomerAsync($"c{i}@test.local")));
        var request = await HaircutAsync(clients[0], TenOClock);

        var responses = await Task.WhenAll(clients.Select(c => c.PostAsJsonAsync("api/appointments", request)));

        Assert.Single(responses, r => r.StatusCode == HttpStatusCode.Created);
        Assert.Equal(4, responses.Count(r => r.StatusCode == HttpStatusCode.Conflict));
    }

    [Theory]
    [InlineData(12, 0)]  // öğle arası
    [InlineData(17, 45)] // mesai bitimine taşıyor
    [InlineData(10, 7)]  // 15 dakikalık aralığa uymuyor
    public async Task Times_outside_the_schedule_are_rejected(int hour, int minute)
    {
        var client = await _factory.CustomerAsync("a@test.local");
        var request = await HaircutAsync(client, new DateTime(2030, 1, 7, hour, minute, 0));

        var response = await client.PostAsJsonAsync("api/appointments", request);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Customers_cannot_cancel_each_others_appointments()
    {
        var owner = await _factory.CustomerAsync("a@test.local");
        var other = await _factory.CustomerAsync("b@test.local");
        var id = await BookAsync(owner, TenOClock);

        var response = await other.DeleteAsync($"api/appointments/{id}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Late_cancellation_is_refused_for_customers_but_not_for_admins()
    {
        var customer = await _factory.CustomerAsync("a@test.local");
        var admin = await _factory.AdminAsync();
        var id = await BookAsync(customer, TenOClock);
        _factory.Clock.Now = TenOClock.AddHours(-1);

        var byCustomer = await customer.DeleteAsync($"api/appointments/{id}");
        var byAdmin = await admin.DeleteAsync($"api/appointments/{id}");

        Assert.Equal(HttpStatusCode.Conflict, byCustomer.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, byAdmin.StatusCode);
    }

    [Fact]
    public async Task Cancelled_slot_can_be_booked_again()
    {
        var client = await _factory.CustomerAsync("a@test.local");
        var id = await BookAsync(client, TenOClock);

        (await client.DeleteAsync($"api/appointments/{id}")).EnsureSuccessStatusCode();

        await BookAsync(client, TenOClock);
    }

    [Fact]
    public async Task Only_admins_can_add_services()
    {
        var customer = await _factory.CustomerAsync("a@test.local");
        var admin = await _factory.AdminAsync();
        var service = new ServiceRequest("Sakal tıraşı", 15, 200);

        Assert.Equal(HttpStatusCode.Forbidden, (await customer.PostAsJsonAsync("api/services", service)).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await admin.PostAsJsonAsync("api/services", service)).StatusCode);
    }

    private static async Task<int> BookAsync(HttpClient client, DateTime start)
    {
        var response = await client.PostAsJsonAsync("api/appointments", await HaircutAsync(client, start));
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<AppointmentResponse>())!.Id;
    }
}
