using MovieList.Domain;

namespace MovieList.Application.Ports;

public interface ITokenIssuer
{
    string Issue(User user);
}
