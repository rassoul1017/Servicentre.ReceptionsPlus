using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http.Extensions;
using System.Collections;
using System.Text.RegularExpressions;

namespace Servicentre.ReceptionsPlus.App.Utilities;
public class RequestOrLocalhostServerAddressesFeature: IServerAddressesFeature {
    public ICollection<string> Addresses { get; }
    public bool PreferHostingUrls {
        get => OriginFeature.PreferHostingUrls;
        set => OriginFeature.PreferHostingUrls = value;
    }
    protected IServerAddressesFeature OriginFeature { get; }
    protected IHttpContextAccessor HttpContextAccessor { get; }
    public RequestOrLocalhostServerAddressesFeature(IServerAddressesFeature originFeature, IHttpContextAccessor httpContextAccessor) {
        OriginFeature = originFeature ?? throw new ArgumentNullException(nameof(originFeature));
        HttpContextAccessor = httpContextAccessor ?? throw new ArgumentNullException(nameof(httpContextAccessor));
        Addresses = new AddressCollection(this);
    }
    class AddressCollection : ICollection<string> {
        private static readonly Regex _WildcardHostRegex = new Regex(@"^((?:[A-Za-z][A-Za-z+-.]*://)?)\*(.*)$");
        public int Count => _feature.OriginFeature.Addresses.Count + (_feature.HttpContextAccessor.HttpContext is null ? 0 : 1);
        public bool IsReadOnly => _feature.OriginFeature.Addresses.IsReadOnly;
        protected IEnumerable<string> Addresses {
            get {
                var context = _feature.HttpContextAccessor.HttpContext;
                if (context is not null) {
                    UriHelper.BuildAbsolute(context.Request.Scheme, context.Request.Host);
                }
                foreach (var address in _feature.OriginFeature.Addresses)
                    yield return _WildcardHostRegex.Replace(address, match => $"{match.Groups[1]}localhost{match.Groups[2]}");
            }
        }
        private readonly RequestOrLocalhostServerAddressesFeature _feature;
        public AddressCollection(RequestOrLocalhostServerAddressesFeature feature) => _feature = feature ?? throw new ArgumentNullException(nameof(feature));
        public void Add(string item) => _feature.OriginFeature.Addresses.Add(item);
        public bool Remove(string item) => _feature.OriginFeature.Addresses.Remove(item);
        public void Clear() => _feature.OriginFeature.Addresses.Clear();
        public bool Contains(string item) => Addresses.Contains(item);
        public void CopyTo(string[] array, int arrayIndex) => Addresses.ToArray().CopyTo(array, arrayIndex);
        public IEnumerator<string> GetEnumerator() => Addresses.GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }
}
